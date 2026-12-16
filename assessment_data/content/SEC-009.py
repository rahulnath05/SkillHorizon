from dsl import L, S, M, R, J
SKILL = 'SEC-009'  # Microsoft Entra ID

# ---------------- L1 Awareness ----------------
L(1,
  know="Authentication versus authorisation; what a tenant is; that Entra ID is the new name for Azure Active Directory; users, security groups and Microsoft 365 groups; built-in admin roles; MFA, self-service password reset (SSPR) and single sign-on; guest (B2B) users; Free versus P1 versus P2 licensing.",
  do="Finds users and groups in the Entra admin center, reads a user's sign-in status, explains MFA and SSO to colleagues, and follows runbooks for simple changes.",
  indep="Works under supervision; makes no role, policy or app changes alone.",
  scope="Read-mostly tasks in one tenant; standard user and group objects.",
  oos="Dynamic groups, role assignment, authentication method policies, Conditional Access and app registrations (L2).",
  mistakes=["Mixing up authentication and authorisation", "Using Global Administrator for routine tasks", "Thinking Entra ID is the same thing as on-premises Active Directory", "Assuming Conditional Access is in the Free tier", "Confusing security groups with Microsoft 365 groups"],
  subs=[("Identity concepts", "Authentication, authorisation and tenants."),
        ("Users, groups and roles", "Group types and built-in admin roles."),
        ("Authentication basics", "MFA and self-service password reset."),
        ("Apps, SSO and external users", "Single sign-on and guest users."),
        ("Product and licensing basics", "Naming and the Free/P1/P2 tiers.")])

S(1, 1, 'recall', "What is the difference between authentication and authorisation?", [
  ("Authentication proves who you are; authorisation decides what you are allowed to do", "Correct: Entra ID signs you in (authN), then roles and permissions decide access (authZ)."),
  ("Authentication decides what you can access; authorisation proves who you are", "This is the reverse."),
  ("They are the same thing", "They are separate steps."),
  ("Authentication is for apps; authorisation is only for administrators", "Both apply to every user and app.")],
  k="authN vs authZ", d=0.25, s=35)
S(1, 1, 'recall', "What is a tenant in Microsoft Entra ID?", [
  ("An organisation's own dedicated instance of Entra ID", "Correct: A dedicated instance of Entra ID that holds one organisation's users, groups and app registrations. Each organisation has its own tenant."),
  ("A single Azure virtual machine", "VMs are Azure resources, not identity directories."),
  ("A licence for one user", "Licences are assigned to users within a tenant."),
  ("A shared directory that every Microsoft customer uses", "Tenants are isolated from each other.")],
  k="tenant meaning", d=0.25, s=35)
S(1, 2, 'recall', "What is the main difference between a security group and a Microsoft 365 group?", [
  ("A Microsoft 365 group adds shared collaboration tools such as a mailbox and Teams", "Correct: A Microsoft 365 group also provides collaboration resources such as a shared mailbox, calendar, SharePoint site and Teams; a security group is mainly for granting access. Choose by purpose."),
  ("Security groups can only hold guest users", "Security groups can hold members and guests alike."),
  ("Microsoft 365 groups cannot be used in Entra ID; they exist only inside Exchange Online", "They are Entra ID objects."),
  ("Security groups always have dynamic membership", "Membership can be assigned or dynamic for either type.")],
  k="group types", d=0.35)
S(1, 2, 'recall', "Why should Global Administrator not be used for everyday admin tasks?", [
  ("It has full control; routine work should use narrower roles", "Correct: It has full control over the tenant; least privilege means using narrower roles (e.g. User Administrator) for routine work. A compromised Global Admin compromises everything."),
  ("Global Administrator cannot reset passwords or manage users' MFA methods", "It can do almost everything, which is the risk."),
  ("It costs extra per sign-in", "Roles are not billed per sign-in."),
  ("It expires after 24 hours", "Assignments do not expire unless set up with PIM.")],
  k="least privilege roles", d=0.3, s=35)
S(1, 3, 'recall', "Which combination is an example of multifactor authentication?", [
  ("A password plus an Authenticator app approval", "Correct: A password plus approving a prompt in the Microsoft Authenticator app on your phone. Something you know plus something you have."),
  ("A password plus the answer to a security question", "Both are things you know, so it is one factor type."),
  ("Two different passwords", "Still a single factor type."),
  ("A username plus a password", "A username is not an authentication factor.")],
  k="MFA factors", d=0.25, s=35)
S(1, 3, 'recall', "What does self-service password reset (SSPR) allow?", [
  ("Users reset or unlock their own password", "Correct: Users reset or unlock their own password after verifying their identity with registered methods. Fewer helpdesk calls."),
  ("Admins reset every user's password at once", "That is not SSPR."),
  ("Users skip MFA permanently", "SSPR does not change MFA requirements."),
  ("Passwords never expire", "Expiry is a separate policy.")],
  k="SSPR", d=0.2, s=30)
S(1, 4, 'recall', "What does single sign-on (SSO) with Entra ID give users?", [
  ("One sign-in gives access to all their connected apps", "Correct: They sign in once with their organisational account and can open connected apps without signing in again. One identity, many apps."),
  ("A different password for each app, stored by Entra ID", "That is a password manager, not SSO."),
  ("Access to every app in the tenant regardless of assignment", "Access still depends on assignment and policies."),
  ("Sign-in without any credentials", "Users still authenticate once.")],
  k="SSO meaning", d=0.2, s=30)
S(1, 4, 'recall', "What is a guest user in Entra ID?", [
  ("An invited external person using their own identity", "Correct: An external person invited through B2B collaboration who signs in with their own identity to access your resources. They keep their home credentials."),
  ("Any employee who has not set up MFA", "MFA status does not make someone a guest."),
  ("A shared account for reception desks and meeting-room screens", "Shared accounts are not guests."),
  ("A user with the Global Reader role", "That is a role assignment, not a user type.")],
  k="guest B2B", d=0.3, s=35)
S(1, 5, 'recall', "Azure Active Directory was renamed in 2023. What is it called now?", [
  ("Microsoft Entra ID", "Correct: same service, new name."),
  ("Azure Identity Services", "This is not the product name."),
  ("Microsoft Defender for Identity", "That is a separate threat detection product for on-premises AD."),
  ("Active Directory Domain Services", "That is the on-premises directory.")],
  k="product rename", fact=True, d=0.15, s=25)
S(1, 5, 'recall', "Which Entra ID licence tier is the minimum needed to use Conditional Access?", [
  ("Microsoft Entra ID P1", "Correct: Conditional Access starts at P1 (included in Microsoft 365 E3/Business Premium)."),
  ("Microsoft Entra ID Free", "Free has security defaults but not Conditional Access."),
  ("Only Microsoft Entra ID P2", "P2 adds risk-based features and PIM; basic Conditional Access needs P1."),
  ("No licence is needed", "Conditional Access is a paid feature.")],
  k="CA licence tier", fact=True, d=0.35, s=35)

# ---------------- L2 Working ----------------
L(2,
  know="Dynamic membership rules, Microsoft Graph PowerShell, least-privilege built-in roles and PIM eligibility, authentication methods policy, security defaults versus Conditional Access, report-only mode, delegated versus application permissions, enterprise app assignment.",
  do="Manages users and groups at scale, assigns the right admin roles, configures MFA methods, builds standard Conditional Access policies with testing, and registers and assigns applications.",
  indep="Carries out standard identity administration alone; asks for review before tenant-wide policy changes.",
  scope="One production tenant with a few thousand users and common SaaS apps.",
  oos="Diagnosing sign-in failures, policy conflicts, hybrid sync and token problems (L3).",
  mistakes=["Writing dynamic rules with the wrong syntax", "Giving Global Administrator when a narrower role exists", "Enforcing a new Conditional Access policy without report-only testing", "Using delegated permissions for unattended background services", "Leaving enterprise apps open to all users"],
  subs=[("Users and groups at scale", "Dynamic groups and scripting with Microsoft Graph PowerShell."),
        ("Admin roles and PIM", "Choosing least-privilege roles, eligible assignments."),
        ("Authentication methods", "Methods policy and security defaults."),
        ("Conditional Access basics", "Building and testing standard policies."),
        ("Applications", "App registrations, permissions and assignment.")])

S(2, 1, 'apply', "Which dynamic membership rule adds every user whose department is Sales?", [
  ("(user.department -eq \"Sales\")", "Correct: the rule syntax is property, operator, value."),
  ("user.department == 'Sales'", "Entra rules use -eq, not ==."),
  ("department = Sales", "The rule needs the user. prefix, an operator and a quoted value."),
  ("(user.department -contains Sales)", "The value must be quoted, and -contains fits partial matches, not exact ones.")],
  k="dynamic rule syntax", d=0.35)
S(2, 1, 'apply', "You need to script bulk user creation for the new HR onboarding process. Which tool should you use today?", [
  ("Microsoft Graph PowerShell (New-MgUser)", "Correct: Microsoft Graph PowerShell SDK (e.g. New-MgUser) or the Graph API. The supported, current interface."),
  ("The MSOnline module (New-MsolUser)", "MSOnline is deprecated and being retired."),
  ("The AzureAD module (New-AzureADUser)", "AzureAD PowerShell is also deprecated."),
  ("dsadd on a domain controller", "That creates on-premises AD users, not cloud users.")],
  k="Graph PowerShell", fact=True, d=0.35)
S(2, 2, 'apply', "Helpdesk staff need to reset passwords for regular (non-admin) users only. Which built-in role fits best?", [
  ("Helpdesk Administrator", "Correct: it can reset passwords for non-administrators and some limited admin roles."),
  ("Global Administrator", "Far more privilege than needed."),
  ("Security Administrator", "Manages security settings; it is not meant for resetting user passwords."),
  ("Application Administrator", "Manages enterprise apps and app registrations.")],
  k="helpdesk role", fact=True, d=0.4)
S(2, 2, 'apply', "With Entra ID P2, an engineer needs the Exchange Administrator role only a few times a month. How should it be assigned?", [
  ("An eligible PIM assignment, activated just in time", "Correct: As an eligible assignment in Privileged Identity Management, activated just in time with justification (and MFA) when needed. No standing privilege."),
  ("As a permanent active assignment", "Standing access is open to abuse all month."),
  ("By sharing a dedicated admin account", "Shared accounts break accountability."),
  ("By making the engineer Global Administrator", "Excessive privilege.")],
  k="PIM eligible", d=0.35)
S(2, 3, 'apply', "You want users to be able to sign in passwordless with the Microsoft Authenticator app. Where do you enable this?", [
  ("The authentication methods policy", "Correct: Authentication methods policy → Microsoft Authenticator, targeted to the right users (passwordless/any mode). Methods are enabled centrally in the authentication methods policy."),
  ("In each user's Office 365 mailbox settings", "Mailbox settings do not control sign-in methods."),
  ("In Entra Connect sync options", "Sync does not configure cloud authentication methods."),
  ("By assigning users the Authentication Administrator role", "That role manages other users' methods; it is not how a method is enabled.")],
  k="auth methods policy", d=0.4)
S(2, 3, 'apply', "A tenant with Entra ID P1 needs MFA for all users, except a documented exclusion for emergency access accounts. What should you use?", [
  ("Conditional Access policies with the emergency accounts excluded", "Correct: Conditional Access policies (after turning off security defaults), with the emergency accounts excluded. Conditional Access allows targeted exclusions and conditions."),
  ("Security defaults with an exclusion group", "Security defaults cannot exclude users."),
  ("Per-user MFA for each person individually", "Legacy, hard to manage and no conditions."),
  ("Leave MFA off and rely on long, complex passwords that expire every 30 days", "Fails the requirement.")],
  k="security defaults vs CA", d=0.45)
S(2, 4, 'apply', "Which Conditional Access configuration requires MFA for anyone holding an administrator role?", [
  ("Users: admin directory roles; Resources: all; Grant: require MFA", "Correct: Users: Directory roles (select the admin roles); Target resources: All resources; Grant: Require multifactor authentication. Targeting by directory role covers anyone assigned those roles."),
  ("Users: All guest users; Grant: Require MFA", "Guests are not the admins."),
  ("Users: Admin roles; Grant: Block access", "This blocks admins completely."),
  ("Users: All users; Resources: all; Session: Sign-in frequency 1 hour", "That forces reauthentication but does not require MFA for admins specifically.")],
  k="CA admin MFA", d=0.35)
S(2, 4, 'apply', "Before enforcing a new Conditional Access policy that blocks access from unmanaged devices, what should you do first?", [
  ("Run it in report-only mode and review the impact", "Correct: Run it in report-only mode and review the sign-in logs and insights to see who would be affected. Measure the impact before enforcing."),
  ("Enable it for all users on a Friday evening", "Risky; there's no impact data and little support."),
  ("Delete existing policies so there are no conflicts", "Removes protection."),
  ("Exclude all users and enable it", "The policy then does nothing, and you learn nothing.")],
  k="CA report-only", d=0.3)
S(2, 5, 'apply', "A background service must read all users' profiles with no user signed in. Which Microsoft Graph permission setup is correct?", [
  ("Application permission User.Read.All, with admin consent", "Correct: daemons use application permissions, which need admin consent."),
  ("Delegated permission User.Read", "Delegated permissions need a signed-in user, and User.Read covers only that user."),
  ("Delegated permission User.Read.All with user consent", "There is still no signed-in user, and admin consent would be needed."),
  ("No permissions; app registrations can read users by default", "Apps get nothing without granted permissions.")],
  k="application vs delegated", d=0.5)
S(2, 5, 'apply', "Only the Finance group should be able to sign in to the 'Expenses' enterprise application. What do you configure?", [
  ("Set 'Assignment required' to Yes and assign Finance", "Correct: Set 'Assignment required?' to Yes on the enterprise app and assign the Finance group. Unassigned users are then refused a token."),
  ("Hide the app from My Apps for other users", "Hidden apps can still be reached directly."),
  ("Remove the app's redirect URI", "This breaks sign-in for everyone."),
  ("Give Finance the Application Administrator role", "That grants admin rights, not app access control.")],
  k="assignment required", d=0.4)

# ---------------- L3 Practitioner ----------------
L(3,
  know="Sign-in log fields and common AADSTS error codes, how multiple Conditional Access policies combine, named locations, legacy authentication, Entra Connect Sync behaviour (UPN suffixes, sync cycle), consent and redirect URI errors, token lifetimes, continuous access evaluation and sign-in frequency.",
  do="Troubleshoots failed and unexpected sign-ins, policy conflicts, sync anomalies and app sign-in errors, and explains the cause using logs.",
  indep="Owns identity troubleshooting for the organisation; escalates design changes.",
  scope="Hybrid tenants with on-premises AD sync, dozens of Conditional Access policies and many integrated apps.",
  oos="Designing the Conditional Access framework, privileged access model, authentication architecture and app governance (L4).",
  mistakes=["Expecting one Conditional Access policy's grant to override another", "Forgetting that legacy protocols cannot do MFA", "Using non-routable UPN suffixes on-premises", "Expecting on-premises changes to show up in the cloud instantly", "Expecting removed access to end before existing tokens expire"],
  subs=[("Sign-in logs and errors", "Reading sign-in logs and error codes."),
        ("Conditional Access evaluation", "How policies and locations combine."),
        ("Hybrid identity sync", "Entra Connect Sync behaviour and timing."),
        ("App authentication and consent", "Redirect URIs and consent prompts."),
        ("Tokens and sessions", "Token lifetime, revocation and sign-in frequency.")])

S(3, 1, 'analyse_debug', "A user cannot sign in to SharePoint. The sign-in log shows: Status Failure, Error code 53003. What does this tell you, and where do you look next?", [
  ("Conditional Access blocked it; check the sign-in's CA details", "Correct: Access was blocked by Conditional Access; open the sign-in's Conditional Access tab to see which policy failed and why. 53003 means blocked by a Conditional Access policy."),
  ("The password is wrong; reset it", "That is error 50126."),
  ("The account is locked by smart lockout", "That is error 50053."),
  ("SharePoint is down; check the service health page", "The error comes from Entra ID, not SharePoint.")],
  k="AADSTS53003", fact=True, d=0.45)
S(3, 1, 'analyse_debug', "A Conditional Access policy requires MFA for all users. The sign-in logs still show successful single-factor sign-ins with Client app = 'IMAP4'. Why?", [
  ("Legacy protocols such as IMAP cannot do MFA; block legacy auth", "Correct: Legacy authentication protocols cannot perform MFA; the policy targets modern clients. Add a policy that blocks legacy authentication. Legacy protocols are a common way around MFA."),
  ("IMAP sign-ins are exempt from Conditional Access logging, so they only look successful", "They are logged, which is how you can see them."),
  ("MFA policies only apply to admins", "The policy targets all users."),
  ("The user registered SMS as a method", "Registered methods do not matter; legacy protocols cannot prompt for MFA.")],
  k="legacy auth bypass", d=0.5)
S(3, 2, 'analyse_debug', "Office staff at HQ are being blocked by this policy, although HQ is excluded. Last month the company switched internet provider. What is the likely cause?", [
  ("HQ's new public IP is not in the 'HQ' named location", "Correct: HQ traffic now leaves from a new public IP that is not in the 'HQ' named location, so Entra ID no longer sees it as HQ. Update the named location's IP ranges. Named locations are matched on the public egress IP."),
  ("Named locations only work with GPS", "IP-based named locations do not use GPS."),
  ("The exclusion needs to be in a separate policy", "The exclusion is fine; the IP data is stale."),
  ("Users must restart their laptops after an ISP change", "Restarting does not change the public IP Entra ID sees.")],
  k="named location IP change", d=0.5,
  code="Policy: Block outside HQ\n  Users: All users (excl. Emergency-Access)\n  Target resources: All resources\n  Conditions > Locations: Include Any location; Exclude 'HQ' (203.0.113.0/27)\n  Grant: Block access", lang="text")
S(3, 2, 'analyse_debug', "Policy A requires MFA for Office 365. Policy B requires a compliant device for Office 365. A user on a personal laptop completes MFA but is still blocked. Why?", [
  ("All applicable policies must be met, and B still fails", "Correct: Every applicable policy must be satisfied; B's compliant-device requirement still fails, even though A is met. Grants are combined with AND across policies."),
  ("Policy A overrides Policy B because it was created first", "Creation order does not matter."),
  ("MFA is not supported on personal devices", "MFA works on any device; compliance is the problem."),
  ("Two policies cannot target the same app", "They can, and all apply.")],
  k="CA policies AND", d=0.5)
S(3, 3, 'analyse_debug', "After Entra Connect Sync was set up, synced users appear as jsmith@contoso.onmicrosoft.com instead of jsmith@contoso.com. On-premises UPNs are jsmith@contoso.local. Why?", [
  ("contoso.local is not a verified domain, so onmicrosoft.com is used", "Correct: contoso.local is not a verified (routable) domain, so Entra ID swaps in the onmicrosoft.com suffix. Add contoso.com as a UPN suffix on-premises, update users, and verify the domain. UPN suffixes must match a verified domain."),
  ("Entra Connect always uses the onmicrosoft.com suffix for newly synced users", "Verified domains are kept as-is."),
  ("The users' mailboxes have not been created yet", "Mailboxes do not decide the UPN."),
  ("Password hash sync is disabled", "The authentication method does not change UPNs.")],
  k="nonroutable UPN suffix", d=0.5)
S(3, 3, 'analyse_debug', "A leaver's AD account was disabled at 10:00, but the sign-in logs show them using Teams at 10:20. Sync runs every 30 minutes. What explains this, and what should the leaver process include?", [
  ("The disable waits for the next sync, and existing tokens stay valid", "Correct: The disable only reaches Entra ID at the next sync cycle, and existing tokens stay valid. The process should also disable the cloud account or force a sync, and revoke sessions (Revoke-MgUserSignInSession). You need both directory state and token revocation."),
  ("Teams caches the user's password for 24 hours, so it keeps signing in", "Teams uses tokens, not cached passwords."),
  ("Disabled users can always use Teams", "Disabled accounts cannot get new tokens."),
  ("The sign-in logs are wrong", "The behaviour is expected.")],
  k="leaver sync and tokens", d=0.55)
S(3, 4, 'analyse_debug', "A developer's new web app fails sign-in with this error. What is the fix?", [
  ("Register the exact redirect URI the app sends", "Correct: Add the exact redirect URI the app sends (scheme, host, port and path) to the app registration's Authentication settings. The redirect URI must match a registered one exactly."),
  ("Grant admin consent for User.Read on the app registration", "Consent errors use different codes."),
  ("Create a new client secret", "Secrets do not affect redirect matching."),
  ("Make the app multi-tenant", "Tenancy is unrelated to the redirect URI.")],
  k="AADSTS50011 redirect", fact=True, d=0.4,
  code="AADSTS50011: The redirect URI 'https://localhost:5001/signin-oidc' specified in the request does not match the redirect URIs configured for the application.", lang="text")
S(3, 4, 'analyse_debug', "Users trying a third-party SaaS app see 'Need admin approval' at sign-in. What is happening?", [
  ("Users can't consent to the requested permissions; an admin must", "Correct: The app asks for permissions that users are not allowed to consent to under the tenant's consent settings; an admin must review and grant consent (or approve it through the admin consent workflow). User consent is restricted, by design."),
  ("The users' licences for the SaaS app have expired in your tenant", "Licence problems give different errors."),
  ("The app is down", "The message comes from Entra ID's consent step."),
  ("MFA is not registered", "MFA registration shows a different prompt.")],
  k="admin consent required", d=0.4)
S(3, 5, 'analyse_debug', "A user was removed from the group that grants access to an internal API, but they can still call it for about another hour. Why?", [
  ("Their existing token keeps the group claim until it expires", "Correct: The access token they already have still carries the group claim until it expires; group changes apply when a new token is issued (unless continuous access evaluation applies). Tokens are snapshots."),
  ("Group membership removals take 24 hours to replicate across Entra ID", "Directory changes are near-real-time; the token is the issue."),
  ("The API ignores tokens", "Then it would not check the group at all."),
  ("The user is a Global Administrator", "Roles do not explain token timing.")],
  k="token claims lag", d=0.55)
S(3, 5, 'analyse_debug', "Users complain about re-entering MFA every hour on managed laptops. This policy is found. What is the cause?", [
  ("The policy's sign-in frequency forces re-authentication hourly", "Correct: The session control forces re-authentication every hour for everyone, managed devices included; scope it to risky or unmanaged scenarios, or lengthen it. Sign-in frequency explains the prompts."),
  ("Authenticator push registrations expire every hour on managed laptops", "Notification timeouts are seconds, not hourly re-prompts."),
  ("Managed laptops cannot keep tokens", "They can; the policy overrides this."),
  ("MFA registration has to be redone every hour", "Registration is persistent.")],
  k="sign-in frequency", d=0.4,
  code="Policy: All users - Session\n  Users: All users\n  Target resources: All resources\n  Session: Sign-in frequency = 1 hour\n  Grant: Require MFA", lang="text")

# ---------------- L4 Advanced ----------------
L(4,
  know="Conditional Access frameworks and naming, authentication strengths, emergency access design, PIM with approval, PHS/PTA/federation trade-offs and staged rollout, managed identities and workload identity federation, consent governance, ID Protection risk policies, log retention and SIEM integration.",
  do="Designs and reviews the tenant's access policies, privileged access model, hybrid authentication and app governance; leads migrations such as AD FS to cloud authentication.",
  indep="Leads identity design for the organisation and coaches admins; works with security architects on enterprise strategy.",
  scope="Large hybrid tenants, many privileged roles and many integrated apps and workloads.",
  oos="Enterprise identity strategy, multi-tenant architecture, organisation-wide passwordless and resilience strategy (L5).",
  mistakes=["Large unmanaged exclusion groups in Conditional Access", "Emergency access accounts that depend on one person or on on-premises systems", "Keeping AD FS without a business need", "Client secrets in app settings instead of managed identities", "Letting users consent to any app"],
  subs=[("Conditional Access architecture", "Policy frameworks, exclusions and rollout."),
        ("Privileged access", "PIM, emergency accounts and admin hygiene."),
        ("Hybrid authentication design", "PHS, PTA, federation and migration."),
        ("Applications and workload identities", "Managed identities and consent governance."),
        ("Identity protection and monitoring", "Risk policies and logs.")])

S(4, 3, 'tradeoff_scenario', "A company still federates with AD FS for Microsoft 365 sign-ins, but has no smart card or third-party MFA needs that require it. What do you recommend?", [
  ("Move to password hash sync via staged rollout and retire AD FS", "Correct: Move to cloud authentication with password hash sync (plus seamless SSO), using staged rollout; it removes the AD FS servers and keeps sign-in working if on-premises fails. Simpler, more resilient, and enables leaked-credential detection."),
  ("Keep AD FS because federation is always more secure", "Federation adds on-premises dependencies and attack surface."),
  ("Move to pass-through authentication because it needs no on-premises components", "PTA needs on-premises agents and depends on AD being available."),
  ("Disable sync and create cloud-only accounts manually", "Loses identity lifecycle integration.")],
  k="ADFS to PHS", d=0.5)
S(4, 4, 'tradeoff_scenario', "An Azure App Service app needs to read secrets from Key Vault. A developer suggests storing an app registration's client secret in app settings. What do you advise?", [
  ("A managed identity granted Key Vault access through RBAC", "Correct: Use a managed identity for the App Service and grant it Key Vault access via RBAC; no secret to store or rotate. Credentials are handled by the platform."),
  ("Store the client secret in app settings with a 2-year expiry", "A long-lived secret that leaks easily and needs rotating."),
  ("Hard-code a certificate in the source repository", "Leaks the credential to anyone with repository access."),
  ("Give the app Global Administrator so it always works", "Massive over-privilege.")],
  k="managed identity", d=0.4)
S(4, 1, 'tradeoff_scenario', "Your tenant has 47 Conditional Access policies created ad hoc, with overlaps nobody understands. What approach do you take?", [
  ("Redesign as a persona-based framework, tested in report-only mode", "Correct: Redesign into a persona-based framework (e.g. admins, internal users, guests, workloads) with naming standards, documented exclusions, and report-only testing before replacing old policies. Understandable, testable and maintainable."),
  ("Merge everything into one big policy", "One policy cannot express different conditions for each persona."),
  ("Delete all policies and start enforcing a fresh set again later", "This leaves the tenant unprotected."),
  ("Leave them as they are because they mostly work", "The unknown overlaps are a risk.")],
  k="CA framework redesign", d=0.5)
S(4, 2, 'spot_the_flaw', "Review this emergency access ('break-glass') account setup. What is the main flaw?", [
  ("It depends on one phone and the same CA policies it must bypass", "Correct: It depends on one person's phone and on the same Conditional Access policies it should bypass in an emergency. Use phishing-resistant FIDO2 keys held securely, exclude it from Conditional Access policies that could lock it out, and alert on every sign-in. Break-glass must work when normal controls fail."),
  ("Its name should not contain 'breakglass'", "A naming preference, not the core risk."),
  ("It should be synced from on-premises AD", "Syncing adds an on-premises dependency, which is worse."),
  ("Global Administrator is too much for an emergency account", "Emergency accounts are meant to have Global Administrator.")],
  k="break glass flaw", d=0.55,
  code="Account: breakglass01@contoso.onmicrosoft.com (cloud-only)\nRole: Global Administrator (permanent)\nMFA: Microsoft Authenticator on the IT manager's phone\nConditional Access: included in all policies (no exclusions)\nMonitoring: none", lang="text")
S(4, 1, 'spot_the_flaw', "Review this policy. What is the most serious problem?", [
  ("A large, unowned, unreviewed exclusion group switches off MFA", "Correct: The exclusion group 'MFA-Exempt' has 312 members and no owner or review, so MFA is quietly off for a large population. Exclusions must be minimal, owned and reviewed."),
  ("Grant should be 'Block access'", "Blocking all users is not the goal."),
  ("Target resources should exclude Office 365, where MFA is handled separately", "That would weaken protection further."),
  ("The policy name is too long", "Cosmetic.")],
  k="large CA exclusion flaw", d=0.4,
  code="Policy: CA001-AllUsers-RequireMFA\n  Users: Include All users; Exclude group 'MFA-Exempt' (312 members, no owner, created 2022)\n  Target resources: All resources\n  Grant: Require multifactor authentication\n  State: On", lang="text")
R(4, 1, "Put the rollout steps for a new tenant-wide Conditional Access policy in order.", [
  ("Design the policy and exclude the emergency access accounts", "Start safe."),
  ("Run it in report-only mode and check the impact with insights and the What If tool", "Measure before enforcing."),
  ("Enforce it for a pilot group and gather feedback", "Limited blast radius."),
  ("Enforce it for everyone, with monitoring and a rollback plan", "Full rollout once the evidence is in.")],
  k="CA rollout order", d=0.35)
R(4, 3, "Put the steps for migrating from AD FS federation to password hash sync in order.", [
  ("Enable password hash sync in Entra Connect and confirm sync health", "Hashes must be in the cloud first."),
  ("Use staged rollout to move pilot groups to cloud authentication", "Test with real users before switching the domain."),
  ("Convert the domain from federated to managed", "The full cut-over."),
  ("Decommission AD FS after monitoring confirms no dependent relying parties", "Remove the old system last.")],
  k="ADFS migration order", d=0.5)
M(4, 2, "Which practices are sound for privileged access in Entra ID? Select all that apply.", ok=[
  ("Make high-privilege roles eligible in PIM, with approval and justification", "Correct: no standing privilege."),
  ("Use separate, cloud-only admin accounts, not the daily user account", "Correct: limits exposure to phishing and on-premises compromise."),
  ("Require phishing-resistant MFA for admin roles with authentication strengths", "Correct: stronger against token and MFA phishing.")], bad=[
  ("Give permanent Global Administrator to every IT staff member", "Too many standing high-privilege accounts."),
  ("Sync admin accounts from on-premises AD", "An on-premises compromise then reaches the cloud admins."),
  ("Share one admin account between the team", "No accountability.")],
  k="privileged access practice", d=0.45, s=110)
M(4, 4, "Which controls are appropriate for governing app consent? Select all that apply.", ok=[
  ("Limit user consent to verified publishers and low-risk permissions", "Correct: reduces illicit-consent attacks."),
  ("Enable the admin consent workflow so users can request review", "Correct: a safe path for legitimate apps."),
  ("Regularly review apps with high-privilege permissions and remove unused ones", "Correct: permissions pile up over time.")], bad=[
  ("Allow users to consent to any app to reduce tickets", "Opens the door to consent phishing."),
  ("Grant Directory.ReadWrite.All to new apps by default", "Extreme over-privilege."),
  ("Disable sign-in logs for service principals", "Removes visibility.")],
  k="consent governance", d=0.45, s=110)
M(4, 5, "Which are sound practices for identity protection and monitoring? Select all that apply.", ok=[
  ("Use risk-based Conditional Access: require MFA for risky sign-ins and a secure password change for high user risk", "Correct: automated response to risk."),
  ("Stream sign-in and audit logs to Log Analytics or a SIEM with retention beyond the portal default", "Correct: investigations often need more than 30 days."),
  ("Alert on emergency access account sign-ins and Conditional Access policy changes", "Correct: high-signal events.")], bad=[
  ("Turn off risk policies to reduce noise", "Removes automated protection."),
  ("Rely on the portal's default log retention for incident investigations", "Default retention is too short."),
  ("Exclude all admins from risk policies", "Admins are the highest-value targets.")],
  k="identity monitoring practice", d=0.45, s=110)

# ---------------- L5 Authority ----------------
L(5,
  know="Zero Trust identity strategy, tenant architecture for mergers and multi-tenant organisations, cross-tenant access and sync, phishing-resistant passwordless roadmaps, identity resilience and policy-as-code, workload identity strategy, joiner-mover-leaver automation, regulatory expectations for identity evidence.",
  do="Sets the organisation's identity strategy, tenant architecture and standards; leads high-risk programmes (M&A, passwordless, AD FS exit); advises executives and auditors.",
  indep="Fully autonomous; the escalation point for identity architects, and influences practice externally.",
  scope="Enterprise or multi-tenant estates with tens of thousands of identities, regulatory scrutiny and multi-year programmes.",
  oos="Nothing above this level; deep identity governance (access reviews, entitlement management) is covered by Microsoft Entra ID Governance.",
  mistakes=["Merging tenants by default after an acquisition", "Passwordless roll-outs that leave weak fallbacks in place", "Treating network location as the main trust signal", "No change control for Conditional Access", "Creating separate tenants per department"],
  subs=[("Identity strategy and Zero Trust", "Identity as the control plane."),
        ("Tenant architecture", "Single vs multi-tenant, M&A and cross-tenant collaboration."),
        ("Identity lifecycle and external identities", "Joiner-mover-leaver, guests and partners."),
        ("Authentication strategy", "Passwordless and phishing-resistant methods."),
        ("Resilience and operations", "Policy-as-code, emergency access and monitoring standards.")])

J(5, 2, 'case_study', "You acquire a 3,000-person company with its own Entra tenant and Microsoft 365. Staff need to collaborate from day one; full integration will take 18 months. What tenant approach do you set? Choose and justify.", [
  ("Collaborate via cross-tenant access and sync now; decide consolidation later", "Correct: Collaborate first through cross-tenant access settings, B2B and cross-tenant sync (or a multitenant organisation), then decide on consolidation based on how far the business will integrate. Immediate collaboration without rushing a risky migration."),
  ("Migrate all users and mailboxes into your tenant within 30 days", "Very high risk and disruption, done before the business model is decided."),
  ("Keep the tenants separate with no collaboration until integration is decided", "Blocks the business case for the acquisition."),
  ("Create shared accounts in each tenant for cross-company work", "No accountability, and a security risk.")],
  rubric=[("Short-term collaboration", 2, "Names cross-tenant mechanisms and why they enable day-one work", "Vague 'collaborate'", "None"),
          ("Long-term decision", 2, "Links consolidation to the business integration model and risk", "Mentions consolidation without criteria", "None"),
          ("Security posture", 1, "Trust settings, MFA trust and Conditional Access for cross-tenant users", "Brief", "None")],
  strong="Day-one collaboration only needs cross-tenant access settings and cross-tenant sync, so people show up as members in each other's tenant without moving mailboxes. Whether to consolidate depends on how far the business integrates, so I'd decide at month 6 with a risk assessment. Meanwhile we trust their MFA claims only after reviewing their Conditional Access setup.",
  weak="Merge the tenants.", k="M&A tenant strategy", d=0.6)
J(5, 4, 'tradeoff_scenario', "Phishing attacks are bypassing push-notification MFA. What authentication strategy do you set for the next 18 months? Choose and justify.", [
  ("Phase in phishing-resistant methods, admins first, retiring weak ones", "Correct: A phased move to phishing-resistant methods (passkeys/FIDO2, Windows Hello for Business, certificate-based auth), enforced with authentication strengths starting with admins and high-risk groups, with weak methods retired. Removes the phishable factor, with risk-based phasing."),
  ("Increase the number of push prompts per sign-in so attackers give up", "Makes MFA fatigue worse."),
  ("Switch everyone to SMS codes", "SMS is weaker and phishable."),
  ("Require password changes every 30 days", "Frequent changes do not stop phishing and hurt usability.")],
  rubric=[("Threat understanding", 2, "Explains why push/OTP can be phished and FIDO2/passkeys cannot (origin binding)", "Partial", "None"),
          ("Phasing", 2, "Prioritises admins and high-risk groups and uses authentication strengths", "No phasing", "None"),
          ("Fallbacks", 1, "Deals with weak fallback methods and recovery", "Brief", "None")],
  strong="Adversary-in-the-middle kits relay push and OTP approvals, while passkeys are bound to the real site's origin, so they cannot be relayed. I'd enforce a phishing-resistant authentication strength for admins first, then finance and executives, then everyone. Recovery moves to Temporary Access Pass, and SMS is removed once coverage passes 95%.",
  weak="Use better MFA.", k="phishing resistant roadmap", d=0.6)
J(5, 1, 'case_study', "The organisation trusts anyone on the corporate VPN. After a VPN credential breach, the board asks for a Zero Trust identity plan. What do you lead with? Choose and justify.", [
  ("Per-request Conditional Access on identity, device and risk; per-app access", "Correct: Make identity the control plane: Conditional Access for every app using user, device compliance and risk signals, per-app access instead of network-wide trust, and VPN dependence reduced over time. Trust is evaluated on each request, not by network location."),
  ("Buy a second VPN from another vendor for redundancy and better encryption", "Keeps the flawed trust model."),
  ("Make VPN passwords longer", "Network-wide trust is still the weakness."),
  ("Block all remote work", "Stops the business rather than managing the risk.")],
  rubric=[("Explicit verification", 2, "Explains using identity, device and risk signals for each access decision", "Partial", "None"),
          ("Least privilege / segmentation", 2, "Per-app access instead of network trust", "Mentions it vaguely", "None"),
          ("Roadmap", 1, "Phased plan and measures", "Brief", "None")],
  strong="The breach worked because being on the VPN meant being trusted. Each app should sit behind Conditional Access that checks the user, device compliance and sign-in risk, and private apps should be published per app through an identity-aware proxy. We'd move the crown-jewel apps first and track the percentage of apps behind Conditional Access.",
  weak="Zero Trust means trust nobody.", k="zero trust identity plan", d=0.55)
J(5, 5, 'case_study', "A misconfigured Conditional Access policy locked out every admin for 4 hours last quarter. What do you mandate? Choose and justify.", [
  ("CA as reviewed code, monitored emergency accounts and config backups", "Correct: Conditional Access managed as code with peer review and staged deployment, two monitored emergency access accounts with phishing-resistant credentials excluded from risky policies, and a configuration backup to restore from. Prevents, contains and recovers."),
  ("Only one person may edit Conditional Access", "Creates a single point of failure."),
  ("Turn off Conditional Access during changes", "Leaves the tenant exposed."),
  ("Make all admins exempt from Conditional Access so they can never be locked out", "Removes protection from the most targeted accounts.")],
  rubric=[("Prevention", 2, "Change control, review, report-only or staged deployment", "Partial", "None"),
          ("Containment / recovery", 2, "Emergency accounts and restore from backup", "Only one of them", "None"),
          ("Monitoring", 1, "Alerts on policy changes and emergency sign-ins", "Brief", "None")],
  strong="Policies should live in a repository and deploy through a pipeline with peer review and report-only staging, which stops the bad change. If something still slips through, two cloud-only emergency accounts with FIDO2 keys can sign in, and a configuration backup lets us restore in minutes. Alerts fire on any policy change and on any emergency account use.",
  weak="Be more careful next time.", k="identity resilience", d=0.55)
J(5, 3, 'tradeoff_scenario', "The tenant has 15,000 guest accounts. Many have not signed in for over a year, and partners are added informally. What lifecycle approach do you set? Choose and justify.", [
  ("Sponsored, expiring guest access with recurring access reviews", "Correct: Govern external access: cross-tenant access settings per partner, access packages with sponsors and expiry, recurring access reviews that remove inactive guests. Guests have owners and expiry, and inactive ones are removed automatically."),
  ("Delete all guests now and re-invite whoever complains about losing access", "Disrupts active partners."),
  ("Block all external collaboration", "Damages the business."),
  ("Keep everything and review once every 3 years", "Risk keeps growing between reviews.")],
  rubric=[("Ownership", 2, "Sponsors or owners for each guest or partner", "Partial", "None"),
          ("Expiry and review", 2, "Time-bound access and recurring reviews", "Mentions one of them", "None"),
          ("Partner-level controls", 1, "Cross-tenant settings or trust per organisation", "Brief", "None")],
  strong="Guests pile up because nobody owns them. I'd move partner onboarding to access packages that each have a sponsor and a 6-month expiry, and run quarterly access reviews that remove anyone inactive for 90 days. Cross-tenant settings control each partner organisation, including whether we trust its MFA.",
  weak="Clean up guests regularly.", k="guest lifecycle governance", d=0.5)
S(5, 1, 'strategy_standards', "What should the organisation's standard be for non-human (workload) identities?", [
  ("Secretless by default: managed identities and workload identity federation", "Correct: Managed identities first; workload identity federation for external CI/CD (no secrets); certificates over client secrets where secrets are unavoidable; owners and reviews for every service principal. Secretless by default, and accountable."),
  ("Long-lived client secrets stored in a wiki", "Easy to leak, and never rotated."),
  ("Use a shared user account with MFA disabled for automation", "Breaks accountability and weakens security."),
  ("Grant every service principal Global Administrator to avoid errors", "Extreme over-privilege.")],
  k="workload identity standard", d=0.45)
S(5, 2, 'strategy_standards', "What is the right default tenant strategy for a single company?", [
  ("One production tenant, with extra tenants only for isolation needs", "Correct: One production tenant for the whole organisation, with separate tenants only for strong isolation needs such as testing identity configuration changes. Avoids fragmentation while allowing safe testing."),
  ("A separate tenant for each department", "Fragments identities, licences and collaboration."),
  ("A separate tenant for each country", "Same problems, with complex cross-tenant access."),
  ("A new tenant every year for a clean start without leftover objects", "Highly disruptive, with no benefit.")],
  k="tenant default", d=0.4)
S(5, 4, 'strategy_standards', "What standard should be set for SMS and voice-call authentication?", [
  ("Treat them as weak fallbacks and phase them out", "Correct: Treat them as weak fallback methods to phase out, replaced by Authenticator and phishing-resistant methods, with a recovery path such as Temporary Access Pass. SMS is open to SIM swap and phishing."),
  ("Make SMS the main method because everyone has a phone", "Convenient, but weak."),
  ("Allow only voice calls", "Has the same weaknesses."),
  ("Remove MFA for anyone without a smartphone", "Leaves accounts unprotected.")],
  k="SMS method standard", fact=True, d=0.35)
M(5, 5, "Which belong in an enterprise identity monitoring standard? Select all that apply.", ok=[
  ("Sign-in, audit and provisioning logs streamed to a SIEM, with retention that meets investigation and regulatory needs", "Correct: evidence is there when needed."),
  ("Alerts on emergency account use and on Conditional Access or authentication method policy changes", "Correct: high-impact changes are watched."),
  ("Regular review of risky users and workload identity sign-ins", "Correct: covers both human and non-human threats.")], bad=[
  ("Rely on the portal's default retention", "Too short for many investigations and audits."),
  ("Turn off audit logs to save cost", "Removes accountability."),
  ("Monitor only failed sign-ins", "Successful malicious sign-ins are the dangerous ones.")],
  k="identity monitoring standard", d=0.45, s=110)
M(5, 3, "Which joiner-mover-leaver standards are sound for workforce identities? Select all that apply.", ok=[
  ("Provision accounts from the HR system of record (inbound provisioning)", "Correct: identity follows authoritative HR data."),
  ("On termination, disable the account automatically and revoke sessions", "Correct: closes access quickly."),
  ("On a role change (mover), recalculate group and app access instead of only adding to it", "Correct: prevents access building up.")], bad=[
  ("Managers email IT to create accounts", "Manual, slow and error-prone."),
  ("Keep leavers' accounts active for 90 days in case they need their files", "Leaves live credentials for people who have gone."),
  ("Movers keep all previous access", "Leads to toxic access build-up.")],
  k="JML standard", d=0.4, s=110)
