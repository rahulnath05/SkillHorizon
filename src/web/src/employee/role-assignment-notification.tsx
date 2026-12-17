import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import {
  getEmployeeNotifications,
  markEmployeeNotificationRead,
  type EmployeeInAppNotification,
} from "../api";

const ROLE_NOTICE_TYPES = new Set(["role_assigned", "role_reassigned"]);

export function RoleAssignmentNotificationBanner() {
  const [notice, setNotice] = useState<EmployeeInAppNotification | null>(null);

  useEffect(() => {
    let live = true;
    void getEmployeeNotifications()
      .then((rows) => {
        if (!live) return;
        const unread = rows.find((row) => row.unread && ROLE_NOTICE_TYPES.has(row.type));
        setNotice(unread ?? null);
      })
      .catch(() => {
        if (live) setNotice(null);
      });
    return () => {
      live = false;
    };
  }, []);

  if (!notice) return null;

  return (
    <div className="emp-role-ntf-wrap">
      <Link
        className="emp-role-ntf"
        to="/workspace/skills#role-proposal"
        onClick={() => {
          void markEmployeeNotificationRead(notice.id).catch(() => undefined);
        }}
      >
        {notice.message}
        <span className="emp-role-ntf-cta">Review role proposal</span>
      </Link>
    </div>
  );
}