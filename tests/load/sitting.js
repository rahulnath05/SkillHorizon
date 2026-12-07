// Slice 20.5. One zone under exam-day load.
//
//   k6 run tests/load/sitting.js                      # the full test: 1,000 sittings + 200 dashboard readers
//   SITTERS=100 READERS=20 k6 run tests/load/sitting.js   # a short smoke run
//   SITTERS=50 PER_VU=100 READERS=0 THINK_MIN=0 THINK_MAX=0 RAMP=0s OFFSET=1400 \
//     k6 run tests/load/sitting.js                       # 19.8 replay: 5,000 sittings back to back
//
// Each sitter is one person (load-1 .. load-N) who signs in, opens a sitting,
// answers every question the server serves with 30-90 s of thinking time, and
// seals. Readers are further load people who open the dashboard every 5-15 s. The run fails
// when any outcome limit in docs/plans/20-assessment-capacity.md is missed.
//
// The script never knows an answer key: it picks a random option, so the
// levels it seals mean nothing. It measures the system, not the people.
import http from "k6/http";
import { check, sleep, fail } from "k6";
import { Counter, Trend, Rate } from "k6/metrics";

const BASE = __ENV.BASE_URL || "http://localhost:8080";
const SITTERS = Number(__ENV.SITTERS || 1000);
const READERS = Number(__ENV.READERS || 200);
const THINK_MIN = Number(__ENV.THINK_MIN || 30);
const THINK_MAX = Number(__ENV.THINK_MAX || 90);
const RAMP = __ENV.RAMP || "5m";
// People load-(OFFSET+1) .. are used, so a second run can start from fresh people.
const OFFSET = Number(__ENV.OFFSET || 0);
// Sittings per virtual user, one after another, each by a different person.
const PER_VU = Number(__ENV.PER_VU || 1);
const READ_FOR = __ENV.READ_FOR || "20m";

const startTime = new Trend("sitting_start_ms", true);
const answerTime = new Trend("sitting_answer_ms", true);
const sealTime = new Trend("sitting_seal_ms", true);
const failures = new Rate("sitting_errors");
const sealed = new Counter("sittings_sealed");
const answers = new Counter("answers_saved");

export const options = {
  // Keep each person's sign-in cookie across iterations (readers loop).
  noCookiesReset: true,
  scenarios: {
    sitters: {
      executor: "per-vu-iterations",
      exec: "sit",
      vus: SITTERS,
      iterations: PER_VU,
      maxDuration: "45m",
    },
    ...(READERS > 0
      ? {
          readers: {
            executor: "constant-vus",
            exec: "read",
            vus: READERS,
            duration: READ_FOR,
            startTime: "1m",
          },
        }
      : {}),
  },
  thresholds: {
    sitting_start_ms: ["p(95)<2000"],
    sitting_answer_ms: ["p(95)<500"],
    sitting_errors: ["rate<0.001"],
    "http_req_failed{scenario:readers}": ["rate<0.001"],
  },
  summaryTrendStats: ["avg", "med", "p(90)", "p(95)", "p(99)", "max"],
};

function think(min, max) {
  sleep(min + Math.random() * (max - min));
}

function shellToken() {
  const res = http.get(`${BASE}/api/shell`, { tags: { name: "shell" } });
  return res.status === 200 ? res.json("requestToken") || "" : "";
}

function post(path, body, token, name) {
  return http.post(`${BASE}${path}`, JSON.stringify(body), {
    headers: { "Content-Type": "application/json", Accept: "application/json", RequestVerificationToken: token },
    tags: { name },
    timeout: "60s",
  });
}

function signIn(subject) {
  let token = shellToken();
  const signin = post("/api/signin", { subjectId: subject }, token, "signin");
  if (signin.status !== 204) return null;
  token = shellToken();
  const workspace = post("/api/workspace", { workspace: "employee" }, token, "workspace");
  if (workspace.status !== 204) return null;
  return shellToken();
}

export function sit() {
  // Spread the sign-ins over the ramp, the way people arrive in an exam window.
  const rampSeconds = parseDuration(RAMP);
  if (__ITER === 0 && rampSeconds > 0) sleep(Math.random() * rampSeconds);
  const subject = `load-${OFFSET + (__VU - 1) * PER_VU + __ITER + 1}`;
  const token = signIn(subject);
  if (!check(token, { "signed in": (value) => !!value })) {
    failures.add(1);
    return;
  }

  const summary = http.get(`${BASE}/api/assessment`, { tags: { name: "assessment" } });
  const wave = summary.status === 200 ? summary.json("wave") : null;
  if (!wave) {
    failures.add(1);
    fail(`${subject} has no open wave (${summary.status})`);
  }

  let res = post("/api/sittings/start", { waveId: wave.waveId }, token, "start");
  startTime.add(res.timings.duration);
  failures.add(res.status !== 200);
  if (res.status !== 200) return;
  let open = res.json();
  const sittingId = open.sittingId;
  // The sitting token comes from the start response. It is not the form token.
  const sitting = open.token;

  let guard = 0;
  while (open.item && guard < 60) {
    guard += 1;
    if (THINK_MAX > 0) think(THINK_MIN, THINK_MAX);
    const item = open.item;
    const body = { token: sitting, sittingId, itemId: item.itemId };
    if (item.freeText) body.responseBody = "I would check the source data, then the joins, then the totals.";
    else body.choiceId = item.choices[Math.floor(Math.random() * item.choices.length)].choiceId;
    res = post("/api/sittings/answer", body, token, "answer");
    answerTime.add(res.timings.duration);
    failures.add(res.status !== 200);
    if (res.status !== 200) return;
    answers.add(1);
    open = res.json();
  }

  if (!open.readyToSeal) {
    failures.add(1);
    return;
  }
  res = post("/api/sittings/seal", { token: sitting, sittingId }, token, "seal");
  sealTime.add(res.timings.duration);
  failures.add(res.status !== 200);
  if (res.status === 200) sealed.add(1);
}

// Every virtual user has its own number across both scenarios, so each one is
// a different person. Readers sign in once and then keep reading.
let readerSignedIn = false;

export function read() {
  if (!readerSignedIn) {
    readerSignedIn = !!signIn(`load-${OFFSET + SITTERS * PER_VU + __VU}`);
    if (!readerSignedIn) {
      failures.add(1);
      sleep(5);
      return;
    }
  }
  const res = http.get(`${BASE}/api/home`, { tags: { name: "home" } });
  check(res, { "dashboard 200": (r) => r.status === 200 });
  think(5, 15);
}

function parseDuration(text) {
  const match = /^(\d+)(s|m)$/.exec(text);
  if (match && Number(match[1]) === 0) return 0;
  if (!match) return 300;
  return Number(match[1]) * (match[2] === "m" ? 60 : 1);
}
