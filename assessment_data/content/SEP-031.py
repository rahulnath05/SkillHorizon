from dsl import L, S, M, R, J
SKILL = 'SEP-031'  # Docker

# ---------------- L1 Awareness ----------------
L(1,
  know="What a container is and how it differs from a virtual machine; images versus containers; registries and tags; the basic docker CLI commands (run, ps, pull, stop, logs); port publishing; that container file changes are lost unless stored in a volume; what a Dockerfile is for.",
  do="Pulls and runs a ready-made image, publishes a port, lists, stops and removes containers, and reads a simple Dockerfile.",
  indep="Follows a guide or a colleague's commands; needs help writing Dockerfiles or troubleshooting.",
  scope="Single containers on a laptop or a sandbox; official images.",
  oos="Writing Dockerfiles, building and pushing images, volumes, networks and Compose (L2).",
  mistakes=["Thinking a container is a lightweight VM with its own kernel", "Assuming 'latest' means the newest version", "Reversing host and container ports in -p", "Storing important data inside the container's writable layer", "Confusing an image with a running container"],
  subs=[("Container concepts", "Containers vs VMs, images vs containers."),
        ("Basic CLI", "docker run, ps, stop and rm, and common flags."),
        ("Images, tags and registries", "Pulling images, tag meaning, Docker Hub."),
        ("Ports and data", "Publishing ports and where data lives."),
        ("Dockerfile basics", "What a Dockerfile is and its key instructions.")])

S(1, 1, 'recall', "How does a container differ from a virtual machine?", [
  ("Containers share the host kernel; VMs each run a full guest OS", "Correct: Containers share the host's operating system kernel and isolate processes; VMs each run a full guest OS on a hypervisor. That is why containers start in seconds and use less memory."),
  ("Containers include their own kernel, so they are fully separate from the host", "That describes a VM; containers use the host kernel."),
  ("Containers can only run on Windows", "Containers run on Linux natively, and on Windows and macOS in other ways."),
  ("Containers are VMs with the network disabled", "Containers have networking; they simply do not virtualise hardware.")],
  k="container vs VM", d=0.3)
S(1, 1, 'recall', "What is the relationship between a Docker image and a container?", [
  ("An image is a read-only template; a container is an instance of it", "Correct: An image is a read-only template; a container is a running (or stopped) instance created from it, with its own writable layer. One image can start many containers."),
  ("They are the same thing with two names", "The image is the template; the container is the instance."),
  ("A container is a compressed image stored in a registry", "Registries store images, not containers."),
  ("An image is created by running a container for the first time", "Images are built from Dockerfiles or pulled; containers come from images.")],
  k="image vs container", d=0.25, s=35)
S(1, 2, 'recall', "What does the -d flag do in docker run -d nginx?", [
  ("Runs the container in the background (detached)", "Correct: Runs the container in the background (detached) and prints its ID. Your terminal is free while the container keeps running."),
  ("Deletes the container when it stops", "That is --rm."),
  ("Downloads the image without running it", "That is docker pull."),
  ("Runs the container in debug mode", "There is no debug meaning for -d in docker run.")],
  k="run detached", d=0.25, s=30)
S(1, 2, 'recall', "Which command lists all containers, including stopped ones?", [
  ("docker ps -a", "Correct: -a shows every container, not just running ones."),
  ("docker ps", "Without -a, only running containers are listed."),
  ("docker images", "That lists images, not containers."),
  ("docker list --stopped", "This is not a docker command.")],
  k="list containers", d=0.2, s=30)
S(1, 3, 'recall', "What does docker pull nginx:1.27 do?", [
  ("Downloads the nginx image tagged 1.27 from the registry", "Correct: Downloads the nginx image with tag 1.27 from the configured registry (Docker Hub by default). Name:tag selects an image version."),
  ("Starts an nginx container on port 1.27", "pull only downloads; it does not start anything."),
  ("Updates the running nginx container to version 1.27", "Running containers are never changed in place."),
  ("Uploads a local nginx image to Docker Hub", "That is docker push.")],
  k="pull with tag", d=0.25, s=35)
S(1, 3, 'recall', "What does the 'latest' tag on an image mean?", [
  ("It is only the default tag name, not a guarantee of newest", "Correct: It is just the default tag name used when no tag is given; it is not guaranteed to be the newest version. 'latest' is a convention, not a promise."),
  ("Docker automatically points it at the most recent build", "Docker only applies the name; publishers decide what it points to."),
  ("It means the image has passed security scanning", "Tags carry no security status."),
  ("It always refers to the long-term-support version", "There is no such rule.")],
  k="latest tag meaning", d=0.4, s=35)
S(1, 4, 'recall', "What does -p 8080:80 mean in docker run -p 8080:80 nginx?", [
  ("Traffic to port 8080 on the host is forwarded to port 80 in the container", "Correct: the host port comes first, then the container port."),
  ("Traffic to container port 8080 is forwarded to host port 80", "This is the reverse order."),
  ("nginx is limited to 80 connections out of 8080", "-p publishes ports; it does not limit connections."),
  ("The container gets 8080 MB of memory and 80% CPU", "Resource limits use --memory and --cpus.")],
  k="port mapping order", d=0.3, s=35)
S(1, 4, 'recall', "A container writes files to /data inside itself, with no volume. What happens to the files when the container is removed with docker rm?", [
  ("They are deleted along with the container's writable layer", "Correct: use a volume or bind mount for data you want to keep."),
  ("They are saved into the image automatically when the container stops", "Images do not change when containers write files."),
  ("They move to the host's /data folder", "Nothing is copied to the host unless it is mounted."),
  ("They stay in the registry", "Registries store images only.")],
  k="data lost without volume", d=0.3, s=35)
S(1, 5, 'recall', "What is a Dockerfile?", [
  ("A text file of build instructions for an image", "Correct: A text file of instructions that docker build follows to create an image. FROM, RUN, COPY, CMD and so on describe how to build the image."),
  ("A log file written by a running container", "Logs come from docker logs, not a Dockerfile."),
  ("A compressed archive of a container's file system", "That would be an export or an image layer."),
  ("A settings file for the Docker Desktop app", "Desktop settings are stored elsewhere.")],
  k="what is Dockerfile", d=0.2, s=30)
S(1, 5, 'recall', "Which Dockerfile instruction sets the base image to build on?", [
  ("FROM", "Correct: for example FROM python:3.12-slim."),
  ("BASE", "BASE is not a Dockerfile instruction."),
  ("IMAGE", "IMAGE is not a Dockerfile instruction."),
  ("RUN", "RUN executes commands during the build.")],
  k="FROM instruction", d=0.2, s=30)

# ---------------- L2 Working ----------------
L(2,
  know="Dockerfile instructions (FROM, WORKDIR, COPY, RUN, ENV, EXPOSE, CMD, ENTRYPOINT), layer caching order, .dockerignore, build/tag/push, named volumes versus bind mounts, user-defined networks and DNS by container name, Docker Compose services, ports and environment.",
  do="Containerises a typical web app, builds and pushes a versioned image, runs a multi-container app locally with Compose, and passes configuration at runtime.",
  indep="Works alone on standard apps; asks for help with failures, image size or security.",
  scope="Development and test environments for one service plus its database or cache.",
  oos="Diagnosing failing builds and containers, signal handling, image size and secret leakage in layers (L3).",
  mistakes=["Copying all source before installing dependencies, which breaks caching", "Using CMD when arguments should be appended to an ENTRYPOINT", "Baking secrets into the image with ENV or COPY", "Using localhost to reach another container", "Forgetting .dockerignore and sending huge build contexts"],
  subs=[("Writing Dockerfiles", "Instruction order and CMD vs ENTRYPOINT."),
        ("Build, tag and push", "Naming, versioning and build context."),
        ("Volumes and bind mounts", "Persisting data and live-editing code."),
        ("Container networking", "User-defined networks and name resolution."),
        ("Compose and configuration", "Compose services, ports and runtime configuration.")])

S(2, 1, 'apply', "For a Python app, which Dockerfile order makes rebuilds fastest after a code-only change?", [
  ("FROM python:3.12-slim → WORKDIR /app → COPY requirements.txt . → RUN pip install -r requirements.txt → COPY . . → CMD [\"python\", \"app.py\"]", "Correct: the dependency layer stays cached until requirements.txt changes."),
  ("FROM python:3.12-slim → WORKDIR /app → COPY . . → RUN pip install -r requirements.txt → CMD [\"python\", \"app.py\"]", "Any code change invalidates COPY . ., so dependencies reinstall every time."),
  ("FROM python:3.12-slim → RUN pip install -r requirements.txt → COPY . . → CMD [\"python\", \"app.py\"]", "requirements.txt is not in the image yet when pip runs, so it fails."),
  ("COPY . . → FROM python:3.12-slim → RUN pip install -r requirements.txt → CMD [\"python\", \"app.py\"]", "FROM must come first in a single-stage Dockerfile; files copied before it are not in the image.")],
  k="layer cache ordering", d=0.4, s=75)
S(2, 1, 'apply', "You want docker run myapp --verbose to pass --verbose to your program. Which line should the Dockerfile use?", [
  ("ENTRYPOINT [\"python\", \"app.py\"]", "Correct: arguments after the image name are appended to ENTRYPOINT."),
  ("CMD [\"python\", \"app.py\"]", "Arguments after the image name replace CMD entirely, so Docker would try to run '--verbose'."),
  ("RUN python app.py", "RUN executes at build time, not when the container starts."),
  ("ENTRYPOINT python app.py", "In shell form the program runs under /bin/sh -c and extra arguments are ignored.")],
  k="ENTRYPOINT vs CMD args", d=0.55)
S(2, 2, 'apply', "Which commands build and publish version 1.4.0 of your API image to the private registry registry.example.com?", [
  ("docker build -t registry.example.com/team/api:1.4.0 . then docker push registry.example.com/team/api:1.4.0", "Correct: the tag includes the registry host, so push knows where to send it."),
  ("docker build . then docker push api", "The image has no name and no registry, so push has nothing to send there."),
  ("docker commit api:1.4.0 then docker upload registry.example.com/team/api:1.4.0 --all-tags", "docker upload is not a command, and commit snapshots a container."),
  ("docker push . -t registry.example.com/team/api:1.4.0", "push takes an existing image name; it does not build.")],
  k="build tag push", d=0.3)
S(2, 2, 'apply', "docker build sends a 1.2 GB context and is slow; the repo contains node_modules and .git. What is the right fix?", [
  ("Add a .dockerignore excluding node_modules and .git", "Correct: Add a .dockerignore that excludes node_modules, .git and other files the build does not need. The build context shrinks and cache busting drops."),
  ("Run docker build with --no-cache", "That makes the build slower and does not shrink the context."),
  ("Delete .git from the repository", "Destroys version control to fix a build setting."),
  ("Add RUN rm -rf node_modules to the Dockerfile", "The context has already been sent by the time RUN executes.")],
  k="dockerignore context", d=0.3)
S(2, 3, 'apply', "Which command runs PostgreSQL so its data survives the container being removed and recreated?", [
  ("docker run -d -v pgdata:/var/lib/postgresql/data postgres:16", "Correct: the named volume pgdata keeps the data directory outside the container."),
  ("docker run -d postgres:16", "Data stays in an anonymous volume that is easy to lose and hard to reattach."),
  ("docker run -d --rm postgres:16", "--rm removes the container, and its anonymous volumes, on exit."),
  ("docker run -d -p 5432:5432 -e PGDATA=/data postgres:16", "Publishing a port does nothing for persistence.")],
  k="named volume postgres", d=0.3)
S(2, 3, 'apply', "During development, you want code edits on your laptop to appear inside the running container immediately. What should you use?", [
  ("A bind mount of the project folder, e.g. -v \"$(pwd)\":/app", "Correct: the container sees the host files directly."),
  ("A named volume such as -v appdata:/app", "A named volume is managed by Docker and does not mirror your project folder."),
  ("docker cp after each change", "This works but is manual and slow."),
  ("Rebuild the image after each change with --no-cache", "Slow; bind mounts exist for this case.")],
  k="bind mount dev", d=0.3)
S(2, 4, 'apply', "Containers 'api' and 'db' must talk to each other by name. What is the right setup?", [
  ("Run both on a user-defined network; api connects to host 'db'", "Correct: docker network create appnet, then run both with --network appnet; api connects to host 'db'. User-defined networks have built-in DNS by container name."),
  ("Run both on the default bridge network and use the name 'db'", "The default bridge has no name-based DNS between containers."),
  ("Use --network host for db only", "This mixes network modes and does not give api a 'db' hostname."),
  ("Hard-code db's current IP address in api's config", "Container IPs change when containers are recreated.")],
  k="user-defined network DNS", d=0.45)
S(2, 4, 'apply', "In a Docker Compose file with services 'web' and 'db', how should web's connection string point to the database?", [
  ("Host db, port 5432", "Correct: Host db, port 5432 (the service name and the container port). Compose puts services on a shared network where each service name resolves."),
  ("Host localhost, port 5432", "localhost inside web is the web container itself."),
  ("Host 127.0.0.1 and the host's published port", "That also points at the web container itself."),
  ("Host docker-compose, port 5432", "There is no host called docker-compose.")],
  k="compose service name", d=0.35)
S(2, 5, 'apply', "In docker-compose.yml, how do you publish the web service's container port 5000 on host port 8000?", [
  ("ports:\n  - \"8000:5000\"", "Correct: HOST:CONTAINER, quoted to avoid YAML parsing surprises."),
  ("ports:\n  - \"5000:8000\"", "This maps host 5000 to container 8000."),
  ("expose:\n  - \"8000\"", "expose only documents ports to other services; it publishes nothing to the host."),
  ("network: 8000->5000", "This is not Compose syntax.")],
  k="compose ports", d=0.3)
S(2, 5, 'apply', "Your container needs an API key at runtime. What is the right way to provide it without putting it in the image?", [
  ("Pass it at run time, e.g. --env-file or a secret", "Correct: Pass it at run time, e.g. --env-file .env (with .env kept out of git and the image) or as a Compose/orchestrator secret. The image stays free of secrets and can be reused across environments."),
  ("Add ENV API_KEY=... to the Dockerfile", "ENV values are stored in the image and visible with docker inspect or history."),
  ("COPY .env /app/.env in the Dockerfile, with .env kept out of git", "The file is then part of an image layer."),
  ("Pass it with --build-arg API_KEY=...", "Build arguments can be recorded in the image history.")],
  k="runtime secrets", d=0.4)

# ---------------- L3 Practitioner ----------------
L(3,
  know="Build cache rules, PID 1 and signal handling, exec versus shell form, exit codes (e.g. 137), container networking (localhost, binding to 0.0.0.0), UID/GID and file permissions on mounts, how layers make deleted files and secrets persist.",
  do="Diagnoses failing builds, containers that exit or restart, unreachable services, permission errors and bloated images, and fixes them.",
  indep="Owns container troubleshooting for the team's services; escalates platform-wide issues.",
  scope="Services moving to shared test and production environments; multi-stage Dockerfiles.",
  oos="Image and supply-chain design, runtime security hardening policy and CI build strategy (L4).",
  mistakes=["Starting daemons in the background as the main process", "Using shell-form CMD so SIGTERM never reaches the app", "Binding the app to 127.0.0.1 inside the container", "Deleting files in a later layer and expecting a smaller image", "Splitting apt-get update and install into separate RUN steps"],
  subs=[("Build and cache problems", "Cache invalidation and stale package indexes."),
        ("Container lifecycle failures", "PID 1, exit codes and graceful shutdown."),
        ("Networking problems", "localhost confusion and interface binding."),
        ("File permissions", "UIDs, bind mounts and non-root users."),
        ("Layers, size and secrets", "Why deleted files and secrets stay in layers.")])

S(3, 1, 'analyse_debug', "Every commit triggers a full npm ci in CI, even when package.json has not changed. Why?", [
  ("COPY . . comes before npm ci, so every code change invalidates it", "Correct: COPY . . comes before RUN npm ci, so any source change invalidates that layer and every layer after it. Copy package*.json first, run npm ci, then copy the rest."),
  ("npm ci never uses the Docker cache", "It is cached like any RUN step if earlier layers are unchanged."),
  ("node:20 is a moving tag, so the base image changes on every build", "The tag can move, but not on every commit."),
  ("WORKDIR disables caching", "WORKDIR has no effect on caching.")],
  k="COPY before install cache bust", d=0.4,
  code="FROM node:20\nWORKDIR /app\nCOPY . .\nRUN npm ci\nCMD [\"node\", \"server.js\"]", lang="dockerfile")
S(3, 1, 'analyse_debug', "Weeks later, this build fails with '404 Not Found' when fetching packages, although nothing in the Dockerfile changed. Why?", [
  ("The cached apt-get update layer holds a stale package index", "Correct: The apt-get update layer is cached with an old package index, so install asks for package versions that no longer exist. Combine update and install in one RUN. RUN apt-get update && apt-get install -y curl keeps the index fresh."),
  ("Debian mirrors block Docker builds", "Mirrors do not block Docker."),
  ("curl cannot be installed in containers built from minimal Debian images", "It can, and often is."),
  ("-y must come before install", "The flag position is fine.")],
  k="apt update cached separately", d=0.55,
  code="FROM debian:12\nRUN apt-get update\nRUN apt-get install -y curl", lang="dockerfile")
S(3, 2, 'analyse_debug', "This container exits immediately after starting. Why?", [
  ("nginx goes to the background, so PID 1 exits and the container stops", "Correct: 'service nginx start' starts nginx in the background and returns; PID 1 exits, so the container stops. Run nginx in the foreground: CMD [\"nginx\", \"-g\", \"daemon off;\"]. A container lives only as long as its main process."),
  ("nginx needs port 443 exposed to start", "EXPOSE does not affect start-up."),
  ("ubuntu images cannot run web servers", "They can; the start-up method is the issue."),
  ("CMD must use the JSON array form or the container will not run at all", "Shell form runs, but the daemon still goes to the background.")],
  k="PID1 background daemon", d=0.45,
  code="FROM ubuntu:24.04\nRUN apt-get update && apt-get install -y nginx\nCMD service nginx start", lang="dockerfile")
S(3, 2, 'analyse_debug', "A container keeps restarting; docker inspect shows ExitCode 137 and OOMKilled: true. What does this mean?", [
  ("It was SIGKILLed for exceeding its memory limit", "Correct: The kernel killed the process with SIGKILL because it went over its memory limit. Raise the limit or fix the memory use. 137 = 128 + 9 (SIGKILL); OOMKilled confirms the cause."),
  ("The application threw an unhandled exception", "That usually gives exit code 1 and no OOMKilled flag."),
  ("The image could not be pulled", "A pull failure stops the container before it starts; there is no exit code 137."),
  ("Port 137 is already in use on the host", "Exit codes are not port numbers.")],
  k="exit 137 OOM", d=0.45)
S(3, 2, 'analyse_debug', "docker stop takes 10 seconds, and the app never runs its shutdown handler. Why?", [
  ("Shell form makes /bin/sh PID 1, and it doesn't forward SIGTERM", "Correct: Shell form runs /bin/sh -c as PID 1, which does not forward SIGTERM to node, so Docker sends SIGKILL after the 10 s timeout. Use exec form: CMD [\"node\", \"server.js\"] (or an init such as --init/tini). The app must be PID 1 or have a proper init that forwards signals."),
  ("docker stop always waits 10 seconds", "It returns as soon as the process exits after SIGTERM."),
  ("Node.js cannot handle SIGTERM", "Node can handle SIGTERM with process.on('SIGTERM')."),
  ("The image needs an EXPOSE line, otherwise signals cannot reach the app", "EXPOSE has nothing to do with signals.")],
  k="shell form signals", d=0.6,
  code="CMD node server.js", lang="dockerfile")
S(3, 3, 'analyse_debug', "In Compose, the 'api' service fails with 'connection refused' to Postgres. Its config has DB_HOST=localhost and the db service is running. Why?", [
  ("localhost is the api container itself; use DB_HOST=db", "Correct: Inside the api container, localhost is the api container itself. Use the service name: DB_HOST=db. Each container has its own network namespace."),
  ("Postgres only accepts connections on port 5433 in Compose", "The default port is still 5432."),
  ("depends_on is missing, so the network is not created", "The Compose network exists regardless of depends_on."),
  ("Compose does not allow database containers", "It does.")],
  k="localhost in container", d=0.35)
S(3, 3, 'analyse_debug', "The container runs with -p 5000:5000, but curl localhost:5000 from the host gets 'connection reset'. The logs show 'Running on http://127.0.0.1:5000'. What is wrong?", [
  ("The app listens on 127.0.0.1 only; it must bind 0.0.0.0", "Correct: The app listens only on the container's loopback interface; published traffic arrives on the container's external interface. Bind to 0.0.0.0, e.g. flask run --host=0.0.0.0. 127.0.0.1 inside the container cannot be reached from outside."),
  ("Port 5000 is reserved on all hosts", "It can be used, though some OSes run services on it; the log shows the real cause."),
  ("-p must be written as -p 127.0.0.1:5000:5000 to reach the app", "That changes the host side, not the app's bind address."),
  ("EXPOSE 5000 is missing", "EXPOSE is documentation; -p publishes the port without it.")],
  k="bind 0.0.0.0", d=0.5,
  code="docker run -p 5000:5000 myflask\n# logs:  * Running on http://127.0.0.1:5000", lang="shell")
S(3, 4, 'analyse_debug', "The container runs as USER node (UID 1000) and writes to a bind-mounted ./uploads folder owned by root on the host. It fails with EACCES. What is the right fix?", [
  ("Make the host folder writable by UID 1000, not run as root", "Correct: Give the host folder ownership or permissions that UID 1000 can write to (or run with a matching --user); do not switch the container to root. Bind mounts keep host ownership and UIDs are numeric, so they must line up."),
  ("Add VOLUME /app/uploads to the Dockerfile so Docker fixes the ownership", "VOLUME creates an anonymous volume and does not fix the bind mount permissions."),
  ("Run the container with --privileged", "This hands out broad host access to fix a file permission."),
  ("Rebuild with --no-cache", "Caching is unrelated to runtime permissions.")],
  k="bind mount UID permission", d=0.5,
  code="docker run --user node -v \"$(pwd)/uploads\":/app/uploads myapp\n# Error: EACCES: permission denied, open '/app/uploads/a.png'", lang="shell")
S(3, 5, 'analyse_debug', "This image is 1.4 GB even though data.tar.gz is deleted. Why?", [
  ("The archive stays in an earlier layer; deleting later doesn't shrink it", "Correct: Each RUN creates a layer; the archive stays in the earlier layer even though a later layer deletes it. Download, extract and delete in one RUN, or use a multi-stage build. Layers are additive."),
  ("rm does not work in Dockerfiles", "rm runs; it just cannot shrink earlier layers."),
  ("Debian base images are always over 1 GB before anything is added to them", "debian:12 is far smaller."),
  ("docker build compresses nothing", "Layers are compressed for transfer, but deleted files still count.")],
  k="deleted file in earlier layer", d=0.5,
  code="FROM debian:12\nARG DATA_URL\nRUN curl -o /tmp/data.tar.gz \"$DATA_URL\"\nRUN tar -xzf /tmp/data.tar.gz -C /opt\nRUN rm /tmp/data.tar.gz", lang="dockerfile")
S(3, 5, 'analyse_debug', "A security review flags this image even though the key is removed in the last step. Why?", [
  ("The key remains in the COPY layer; use a BuildKit SSH mount", "Correct: The private key is still stored in the layer created by COPY and can be pulled out of the image. Use BuildKit secret or SSH mounts (RUN --mount=type=ssh) instead. Secrets must never enter a layer."),
  ("RUN rm cannot delete files in /root", "It can; the earlier layer still holds the file."),
  ("git clone over SSH is not allowed inside Dockerfile RUN steps", "It is allowed; the key handling is the problem."),
  ("The image needs USER root", "It already runs these steps as root.")],
  k="secret in layer", d=0.55,
  code="FROM alpine:3.20\nRUN apk add --no-cache git openssh-client\nCOPY id_rsa /root/.ssh/id_rsa\nRUN git clone git@git.acme.internal:acme/private-lib.git /src\nRUN rm /root/.ssh/id_rsa", lang="dockerfile")

# ---------------- L4 Advanced ----------------
L(4,
  know="Multi-stage builds and minimal bases (slim, distroless, scratch), BuildKit cache mounts and registry caches, immutable tagging and digests, image signing, SBOMs and vulnerability scanning, runtime hardening (non-root, capabilities, read-only filesystems, seccomp), resource limits, health checks and logging drivers.",
  do="Designs the team's image and build approach, reviews Dockerfiles and run configurations for security and efficiency, and sets operational defaults.",
  indep="Leads container practice for a team or product and coaches others; works with platform and security teams on wider policy.",
  scope="Many services in CI/CD and production orchestration; security and cost constraints.",
  oos="Organisation-wide platform choice, supply-chain policy, licensing and cost governance (L5).",
  mistakes=["Shipping build tools in runtime images", "Deploying mutable tags such as latest", "Mounting the Docker socket into application containers", "Running as root with full capabilities", "Writing logs to files inside the container"],
  subs=[("Image design", "Multi-stage builds, base images and keeping secrets out."),
        ("Supply chain and tagging", "Immutable tags, digests, scanning and signing."),
        ("Build performance", "BuildKit caching and image size."),
        ("Runtime security", "Least privilege at run time."),
        ("Operations", "Restarts, limits, health checks and logs.")])

S(4, 1, 'tradeoff_scenario', "A Go service image is built FROM golang:1.23 and is 900 MB with a compiler and shell inside. What is the best change, and its main trade-off?", [
  ("Multi-stage build into distroless; you lose an in-image shell for debugging", "Correct: Multi-stage: compile in golang:1.23, copy the static binary into a distroless or scratch image. The trade-off is no shell for interactive debugging. Far smaller image and attack surface; debugging moves to ephemeral debug containers or logs."),
  ("Switch FROM golang:1.23 to ubuntu:24.04 and install only the Go packages that are needed", "Still ships a compiler and a full OS."),
  ("Run docker image prune after each build", "This cleans local disk; it does not shrink the shipped image."),
  ("Compress the image with gzip before pushing", "Registries already compress layers; runtime contents are unchanged.")],
  k="multi-stage distroless", d=0.45)
S(4, 2, 'tradeoff_scenario', "Production pulls myapp:latest. A rollback last week redeployed the wrong code. What tagging approach do you set?", [
  ("Immutable version tags, deployed by digest", "Correct: Deploy immutable version tags (e.g. 1.8.3 or the git SHA), pinned by digest in manifests, and make tags immutable in the registry. Every deployment refers to exactly one image, so rollbacks are exact."),
  ("Keep latest but rebuild it more often", "Still mutable; you can't tell what is running."),
  ("Use date tags that are overwritten each day", "Overwriting tags makes them mutable again."),
  ("Tag images by environment (dev, test, prod) and move the tags", "Moving tags hides which build is deployed.")],
  k="immutable tags digests", d=0.4)
S(4, 3, 'tradeoff_scenario', "CI image builds take 12 minutes because every run downloads all dependencies on a fresh runner. What is the most effective fix?", [
  ("BuildKit registry cache plus cache mounts for package managers", "Correct: Enable BuildKit caching: registry cache export/import (--cache-to/--cache-from) and RUN --mount=type=cache for package managers. Cache survives fresh runners, and dependency downloads are reused."),
  ("Always build with --no-cache for reproducibility", "This makes every build slow by design."),
  ("Move to a larger CI runner", "It helps CPU a little, but downloads still repeat."),
  ("Combine the whole Dockerfile into one RUN instruction", "One huge layer caches worse.")],
  k="CI build cache", d=0.5)
S(4, 1, 'spot_the_flaw', "Review this Dockerfile. What is the most serious problem?", [
  ("The AWS secret is baked into the image via ENV", "Correct: The AWS secret is baked into the image through ENV, so anyone who can pull the image can read it with docker inspect. Credentials must come from runtime identity or secrets."),
  ("python:3.12-slim should be python:3.12", "slim is a sensible, smaller choice."),
  ("USER app should come before COPY", "The order of USER here is fine for running as non-root."),
  ("EXPOSE 8000 is required for the app to receive traffic", "EXPOSE is documentation only and is present anyway.")],
  k="secret in ENV flaw", d=0.3,
  code="FROM python:3.12-slim\nWORKDIR /app\nCOPY requirements.txt .\nRUN pip install --no-cache-dir -r requirements.txt\nCOPY . .\nENV AWS_SECRET_ACCESS_KEY=example-not-a-real-key-123\nRUN useradd -m app\nUSER app\nEXPOSE 8000\nCMD [\"gunicorn\", \"-b\", \"0.0.0.0:8000\", \"app:app\"]", lang="dockerfile")
S(4, 4, 'spot_the_flaw', "A team runs its public web app like this so that it can 'check container status'. What is the main flaw?", [
  ("The socket mount and --privileged give root-level control of the host", "Correct: Mounting the Docker socket (and --privileged) gives the container control equivalent to root on the host; one app compromise becomes a host compromise. Use a read-only status API or the orchestrator's health features instead."),
  ("Port 443 should be 8443", "The port choice is not the security issue."),
  ("--restart unless-stopped should be always", "The restart policy is minor next to host takeover."),
  ("The image name should include a registry hostname so the host can verify where it came from", "Naming is not the risk here.")],
  k="docker socket mount flaw", d=0.45,
  code="docker run -d --privileged \\\n  -v /var/run/docker.sock:/var/run/docker.sock \\\n  -p 443:8443 --restart unless-stopped acme/webapp:2.3.1", lang="shell")
R(4, 2, "Put the stages of a secure image delivery pipeline in order.", [
  ("Build from a pinned, approved base image using a multi-stage Dockerfile", "Start from a trusted, minimal base."),
  ("Scan the image for vulnerabilities and generate an SBOM", "Know what is inside before publishing."),
  ("Sign the image and push it to the private registry", "Signing proves where it came from."),
  ("Deploy by digest through an admission policy that verifies the signature", "Only verified images run.")],
  k="secure pipeline order", d=0.5)
R(4, 5, "A production container keeps restarting. Put the troubleshooting steps in the most efficient order.", [
  ("Check status, exit code and restart count (docker ps -a, docker inspect)", "Find out how it is failing."),
  ("Read the last log output (docker logs --tail)", "Logs usually explain the exit."),
  ("Check OOMKilled, resource limits and health-check settings", "Rule out the platform killing it."),
  ("Reproduce interactively with an overridden entrypoint (docker run -it --entrypoint sh)", "Dig deeper only when the evidence is not enough.")],
  k="restart loop triage order", d=0.45)
M(4, 4, "Which runtime settings follow least privilege for a typical web service container? Select all that apply.", ok=[
  ("Run as a non-root user (USER in the image or --user)", "Correct: limits the damage of a compromise."),
  ("--cap-drop ALL, adding back only the capabilities that are needed", "Correct: removes kernel privileges the app does not use."),
  ("--read-only root filesystem with tmpfs for paths that need writing", "Correct: stops attackers changing binaries."),
  ("Keep the default seccomp profile enabled", "Correct: blocks dangerous system calls.")], bad=[
  ("--privileged for compatibility", "Gives nearly full host access."),
  ("--security-opt seccomp=unconfined to avoid odd errors", "Removes a key kernel protection.")],
  k="runtime least privilege", d=0.5, s=120)
M(4, 3, "Which techniques reduce the size of a shipped image? Select all that apply.", ok=[
  ("Multi-stage builds that copy only runtime artefacts into the final stage", "Correct: build tools stay behind."),
  ("Slim or distroless base images", "Correct: fewer OS packages."),
  ("Cleaning package-manager caches in the same RUN that installs packages", "Correct: nothing left over in the layer."),
  ("A .dockerignore so stray files are not copied in", "Correct: stops accidental COPY bloat.")], bad=[
  ("Running docker image prune on the build server", "Frees local disk; the image itself is unchanged."),
  ("Adding a VOLUME instruction for /usr", "Does not shrink anything and causes odd behaviour.")],
  k="image size techniques", d=0.4, s=110)
M(4, 5, "Which practices are sound for running containers in production? Select all that apply.", ok=[
  ("Set memory and CPU limits per container", "Correct: one noisy container cannot starve others."),
  ("Define a health check that reflects real readiness", "Correct: lets the platform restart or route around failures."),
  ("Log to stdout/stderr and configure the logging driver with rotation or shipping", "Correct: standard collection, with no disk filling up.")], bad=[
  ("Write logs to files inside the container's writable layer", "Logs vanish with the container and fill the disk."),
  ("Run an SSH server in each container for debugging", "Adds attack surface; use exec or debug containers."),
  ("Use --restart always with no health check as the only resilience", "Hides crash loops and does not catch hung processes.")],
  k="production run practices", d=0.4, s=110)

# ---------------- L5 Authority ----------------
L(5,
  know="Container platform options (managed Kubernetes, serverless containers, Swarm), the OCI standards, software supply-chain frameworks (SBOM, signing, provenance), Docker Desktop licensing, golden-path tooling, registry economics and organisation-wide runtime policy.",
  do="Sets the organisation's container strategy and standards; decides on platforms, base-image programmes and supply-chain controls; handles licensing and cost governance.",
  indep="Fully autonomous; the escalation point for container experts, and influences practice externally.",
  scope="Hundreds of services and many teams; security, licensing and multi-year cost consequences.",
  oos="Nothing above this level; Kubernetes itself is a separate skill.",
  mistakes=["Letting every team choose its own platform", "Treating base-image patching as each team's problem", "Ignoring Docker Desktop licence terms in a large company", "Patching running containers instead of rebuilding", "Writing standards with no automated enforcement"],
  subs=[("Platform strategy", "Choosing and standardising the container runtime platform."),
        ("Supply-chain security", "Base images, signing, SBOM, provenance and admission."),
        ("Developer standards and golden paths", "Templates, linting and dev environments."),
        ("Licensing and governance", "Tool licensing, policy and ownership."),
        ("Cost and reliability at scale", "Registry cost, patch SLAs and resilience.")])

J(5, 1, 'case_study', "60 teams deploy containers in 5 different ways (VMs with Compose, Swarm, two Kubernetes flavours, a PaaS). Incidents and costs are rising. What direction do you set? Choose and justify.", [
  ("Standardise on managed platforms matched to workload type, with a migration path", "Correct: Standardise on a managed platform (managed Kubernetes, or serverless containers for simpler workloads) with OCI images as the contract and a paved migration path. Less operational variety, with the right tool by workload type."),
  ("Run self-managed Docker Swarm everywhere, because it is simpler than any managed service", "Self-managing adds operational load, and the ecosystem is limited."),
  ("Let each team keep its own approach but share a wiki", "The causes of incidents and cost remain."),
  ("Move everything to Docker Compose on large VMs", "No scheduling, self-healing or scaling across hosts.")],
  rubric=[("Reduces variety", 2, "Explains why fewer platforms lower incidents and cost", "Mentions standardising without the reason", "None"),
          ("Fit by workload", 2, "Distinguishes simple workloads (serverless) from complex ones (Kubernetes), or similar", "One-size-fits-all with no reason", "None"),
          ("Migration plan", 1, "Phasing, golden paths or support for teams", "Brief", "None")],
  strong="Five deployment models mean five sets of runbooks and skills, which is where the incidents come from. I'd offer a managed Kubernetes platform for complex services and serverless containers for simple stateless ones. OCI images stay the contract either way. Teams migrate in waves using templates, and new services must use the paved path.",
  weak="Use Kubernetes.", k="container platform standard", d=0.55)
J(5, 2, 'tradeoff_scenario', "A widely used public base image was found to contain a backdoor and reached 30 of your services. What supply-chain policy do you introduce? Choose and justify.", [
  ("Curated, signed internal base images, with admission control", "Correct: A curated set of internal approved base images, rebuilt automatically for CVE fixes, signed with SBOMs, with admission control allowing only signed images from your registry. Controls the entry point and proves what runs."),
  ("Ban public images and have each team build its OS from scratch", "Unrealistic, and creates many unmaintained bases."),
  ("Ask developers to check images manually before use", "Does not scale and misses hidden compromises."),
  ("Scan images once a year", "Far too slow for active threats.")],
  rubric=[("Controls the entry point", 2, "Explains curated bases and allowing only trusted sources", "Partly", "None"),
          ("Verification at deploy", 2, "Signing or admission control stops untrusted images", "Mentions scanning only", "None"),
          ("Sustainability", 1, "Automated rebuilds and ownership of the base images", "Brief", "None")],
  strong="The compromise came in through an uncontrolled base, so a platform team should own a small set of approved bases mirrored into our registry and rebuilt automatically when fixes land. Images are signed with SBOMs attached, and admission control rejects anything unsigned. Even if a team pulls something unexpected, it cannot reach production.",
  weak="Scan everything.", k="curated base image policy", d=0.6)
J(5, 4, 'case_study', "Your company has 2,000 employees, and 400 developers use Docker Desktop without a paid subscription. Legal asks for your recommendation. Choose and justify.", [
  ("Treat it as a licensing gap: license Desktop or move to an alternative", "Correct: Treat this as a licensing gap: inventory usage, then either buy Docker subscriptions for those who need Desktop or move to an evaluated alternative (e.g. Rancher Desktop or Podman), with a deadline. Docker Desktop's free use excludes larger companies (250+ employees or over $10M revenue)."),
  ("Do nothing, because Docker is open source and free for any company to use", "Docker Engine is open source; Docker Desktop has commercial licence terms."),
  ("Ban containers on developer machines", "Damages productivity and avoids the decision."),
  ("Tell developers to use personal accounts", "Personal use does not cover commercial work at a large company.")],
  rubric=[("Correct licensing understanding", 2, "Explains that Desktop's free tier excludes large companies, while Engine/CLI is open source", "Partly right", "Wrong"),
          ("Decision options", 2, "Weighs subscription cost against alternative tools and migration effort", "Only one option", "None"),
          ("Execution", 1, "Inventory, deadline, communication", "Brief", "None")],
  strong="Docker Desktop is free only for small businesses, personal use, education and non-commercial open source. At 2,000 staff we are out of compliance. I'd inventory installs, price subscriptions against moving to Rancher Desktop or Podman, pilot the alternative with a few teams, and finish within a quarter.",
  weak="It's fine, Docker is free.", k="Docker Desktop licensing", fact=True, d=0.55)
J(5, 3, 'tradeoff_scenario', "Dockerfile quality varies wildly across 200 repositories. How do you raise the baseline without slowing teams? Choose and justify.", [
  ("Golden-path templates plus automated linting in CI", "Correct: Golden-path templates (base Dockerfiles, devcontainer/Compose setups) plus automated linting (e.g. hadolint) and policy checks in CI, with an exception process. The easy path becomes the right path, and checks stop drift."),
  ("A central team rewrites all 200 Dockerfiles once", "It doesn't scale, and quality drifts again."),
  ("Publish a long PDF of guidelines", "Rarely read, never enforced."),
  ("Block all merges until every Dockerfile is perfect", "Halts delivery."),
  ],
  rubric=[("Makes the right way easy", 2, "Templates and paved paths", "Mentions templates without the reason", "None"),
          ("Automated enforcement", 2, "Linting and policy checks in CI", "Manual review", "None"),
          ("Pragmatism", 1, "Exceptions or phased adoption", "Brief", "None")],
  strong="Teams copy whatever is closest, so I'd make the closest thing a maintained template for each language. hadolint and a few policy checks in CI catch regressions automatically, and documented exceptions let edge cases move without anyone working around the system.",
  weak="Write guidelines.", k="golden path Dockerfiles", d=0.5)
J(5, 5, 'case_study', "Container registry storage and egress costs tripled in a year. 70% of images are never pulled after 90 days. What do you mandate? Choose and justify.", [
  ("Retention rules, pull-through caches and shared base layers", "Correct: Retention policies that keep released and recently used tags, pull-through caches near clusters, and shared base layers to improve deduplication. Targets unused storage and repeated egress directly."),
  ("Delete every image older than 30 days", "Breaks rollbacks and audit needs for released versions."),
  ("Move the registry to a bigger, faster storage tier to cover the growth", "Raises cost."),
  ("Ask teams to push less often", "Slows delivery without fixing retention.")],
  rubric=[("Targets the cost drivers", 2, "Links retention to stale images, and caching to egress", "Partly", "None"),
          ("Protects needs", 2, "Keeps released/rollback images and audit needs", "Mentions safety vaguely", "None"),
          ("Measurement", 1, "Tracks cost and usage after changes", "Brief", "None")],
  strong="Most of the storage is images nobody pulls, so retention rules should keep release tags and the last N builds and expire the rest. Pull-through caches in each region cut egress. Shared bases make layers deduplicate. We'd track monthly cost per team to confirm the effect.",
  weak="Delete old images.", k="registry cost governance", d=0.5)
S(5, 1, 'strategy_standards', "Why should the organisation's standard be 'OCI images and OCI-compliant runtimes' rather than 'Docker-only'?", [
  ("OCI is open, so images run on any compliant runtime", "Correct: OCI is an open standard, so images run on containerd, CRI-O, Podman and managed platforms; tooling can change without rebuilding everything. Avoids lock-in to one tool."),
  ("OCI images are always smaller than Docker images", "Docker builds OCI-compatible images; size is not the point."),
  ("Docker images cannot run on Kubernetes", "They can, because they are OCI-compatible."),
  ("OCI images do not need a registry", "They are still distributed through registries.")],
  k="OCI standard strategy", d=0.45)
S(5, 4, 'strategy_standards', "What default runtime policy should the platform enforce for all workloads?", [
  ("Non-root, unprivileged, least-capability, enforced by admission policy", "Correct: Non-root, no privileged mode, dropped capabilities, read-only root filesystem where possible, enforced by admission policy with documented exceptions. Secure by default, with controlled exceptions."),
  ("Whatever each Dockerfile specifies, reviewed by the security team once a year", "Gives no consistent protection."),
  ("Privileged mode on, so legacy apps work", "Makes every workload a host-escape risk."),
  ("Only scan images; runtime settings do not matter", "Runtime privileges decide how big the damage from a compromise can be.")],
  k="default runtime policy", d=0.4)
S(5, 5, 'strategy_standards', "A critical CVE is announced in a base image used by 120 services. What is the right organisational standard for responding?", [
  ("Rebuild from the patched base and redeploy within a patch SLA", "Correct: Rebuild images from the patched base and redeploy through the normal pipeline within a defined patch SLA, tracked by an SBOM inventory. Immutable rebuilds are repeatable and auditable."),
  ("exec into running containers and patch them with the package manager", "Changes are lost on restart and drift from the image."),
  ("Wait for each team's next feature release", "Exposure lasts as long as the slowest team."),
  ("Turn off scanning to avoid alert fatigue", "Hides the risk.")],
  k="CVE patch standard", d=0.35)
M(5, 2, "Which controls belong in a container supply-chain standard? Select all that apply.", ok=[
  ("Sign images and verify signatures at deploy time", "Correct: proves where an image came from."),
  ("Produce an SBOM for every image", "Correct: shows exposure when CVEs land."),
  ("Pin base images by digest and update them through automated pull requests", "Correct: reproducible and still current."),
  ("Scan in CI and continuously in the registry", "Correct: catches newly disclosed CVEs.")], bad=[
  ("Trust any Docker Hub image with more than a million pulls", "Popularity is not provenance."),
  ("Skip scanning for internal-only services", "Internal services are frequent pivot points.")],
  k="supply chain controls", d=0.45, s=120)
M(5, 4, "Which rules belong in an organisation-wide container standard? Select all that apply.", ok=[
  ("Images carry OCI labels for owner, source repository and version", "Correct: makes images traceable."),
  ("No secrets in images; credentials come from runtime identity or a secret store", "Correct: images are widely distributed."),
  ("Base images have named owners and an end-of-life policy", "Correct: someone is accountable for patching.")], bad=[
  ("Deployments must use the latest tag", "Mutable and not reproducible."),
  ("--privileged allowed by default", "Insecure default."),
  ("SSH enabled in every container", "Unnecessary attack surface.")],
  k="org container standard", d=0.4, s=110)
