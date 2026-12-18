// Generated from contracts/EStudy.Api.v2.json. Run npm run contracts:v2:generate.
// Frozen contract. Do not edit generated types.
export interface paths {
  '/api/v2/admin/accounts': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List accounts
     * @description Search accounts and states. Never return password, tokens or credential images.
     */
    get: operations['listAccounts'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/accounts/{userId}/permission-groups': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    /**
     * Set admin groups
     * @description Replace group memberships of an Admin. Effective permissions are the union of groups.
     */
    put: operations['setAdminGroups'];
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/accounts/{userId}/state': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Change account state
     * @description Audit private reason. Suspended account loses active access. Return generic suspension message only to the affected user.
     */
    post: operations['changeAccountState'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/assets/{assetId}/block': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Block asset
     * @description Revoke public and private delivery. Never expose storage details.
     */
    post: operations['blockAsset'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/audit': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List audit entries
     * @description Restricted, newest first. Redact secrets.
     */
    get: operations['listAuditEntries'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/class-reviews': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List class reviews
     * @description List current and historical rounds. Only isCurrent is actionable.
     */
    get: operations['listClassReviews'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/classes/{classId}/reviews/{reviewId}/decisions': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Decide class review
     * @description Only pending current round. Return requires reason. Approved class remains closed until Teacher opens it.
     */
    post: operations['decideClassReview'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/classes/{classId}/visibility': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Set class visibility
     * @description Hiding stops study and delivery without erasing progress. Audit decision.
     */
    post: operations['setClassVisibility'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/dashboard': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get admin dashboard
     * @description Scope metrics by rights. Default first day of month through today. Pending queues unaffected by range.
     */
    get: operations['getAdminDashboard'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/lessons/{lessonId}/versions/{versionId}/block': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Block version
     * @description Stop even pinned attempts and file access. Reconcile tasks as in M06.
     */
    post: operations['blockVersion'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/lessons/{lessonId}/visibility': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Set lesson visibility
     * @description Replace pending tasks for withdrawn lessons. Exempt immediately if no suitable substitute. Preserve completed work.
     */
    post: operations['setLessonVisibility'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/paths': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Create path version
     * @description New pathKey if omitted. For an existing key, create a newer draft. Groups on previously published paths stay immutable.
     */
    post: operations['createPathVersion'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/paths/{pathId}/publish': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Publish path
     * @description Only approved vocabulary items and eligible self-study lessons. Never rewrite pinned plans.
     */
    post: operations['publishPath'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/permission-groups': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Create permission group
     * @description Only assignable rights. Audit changes.
     */
    post: operations['createPermissionGroup'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/permission-groups/{groupId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    /**
     * Update permission group
     * @description Replace permissions atomically. Invalidate authorization caches.
     */
    put: operations['updatePermissionGroup'];
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/permissions': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get permissions
     * @description List assignable work groups and permitted capability codes.
     */
    get: operations['getPermissions'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/planning-options': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get planning settings
     * @description Read current daily minute options with stamp.
     */
    get: operations['getPlanningSettings'];
    /**
     * Set planning settings
     * @description Unique ascending positive minutes, no retroactive edits of existing plans.
     */
    put: operations['setPlanningSettings'];
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/teacher-applications': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List teacher applications
     * @description Filter applications by current state. Evidence via T22.
     */
    get: operations['listTeacherApplications'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/teachers': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Create teacher
     * @description New email only. Create Teacher directly and send activation link. Do not duplicate existing accounts.
     */
    post: operations['createTeacher'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/teachers/{userId}/decisions': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Decide teacher
     * @description Cannot self-approve. Approval replaces Learner, preserves userId, history and social rights. Revoke old sessions immediately.
     */
    post: operations['decideTeacher'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/topics': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Create topic
     * @description Create unique slug under optional parent.
     */
    post: operations['createTopic'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/topics/{topicId}/move': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Move topic
     * @description Validate parent and reject self or descendant even under concurrent changes.
     */
    post: operations['moveTopic'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/vocabulary-imports': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Import vocabulary
     * @description Upload separate Oxford3000 or Oxford5000 XLSX. Keep source labels. Never infer the first list by truncation.
     */
    post: operations['importVocabulary'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/vocabulary-imports/{importId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get vocabulary import
     * @description Inspect matched wordIds, suggested topics and validation failures.
     */
    get: operations['getVocabularyImport'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/vocabulary-imports/{importId}/rows/{rowId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    /**
     * Decide vocabulary row
     * @description Only approved and validated mappings may be used by M08 and M09.
     */
    put: operations['decideVocabularyRow'];
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/admin/xp/{grantId}/reverse': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Reverse xp
     * @description Reverse an existing positive grant once. Preserve original uniqueness. No negative total.
     */
    post: operations['reverseXp'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/attempts': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Start attempt
     * @description Claim device first. Pin version on creation. Resume matching open attempt. Open current class version clears its new-version indicator. Restart requires explicit confirmation and latest stamp.
     */
    post: operations['startAttempt'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/attempts/{attemptId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get attempt
     * @description Read pinned content and submitted answers. Hide keys and target text before disclosure. No draft text and no replayed XP.
     */
    get: operations['getAttempt'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/attempts/{attemptId}/actions': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Act on attempt
     * @description Validate block and stamp. Complete, match at most one task, award XP and persist receipt in one transaction. No client scores. No class XP.
     */
    post: operations['actOnAttempt'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/attempts/{attemptId}/assets/{assetId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get attempt asset
     * @description Check current owner, lease, block reference, membership, pinned version and Ready asset before every full or ranged read.
     */
    get: operations['getAttemptAsset'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/confirm-email': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Confirm email
     * @description Consume a single-use email token. Sign in using A03 after verification.
     */
    post: operations['confirmEmail'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/csrf': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get csrf token
     * @description No-store. Establish antiforgery cookie and return token before any write, including anonymous authentication.
     */
    get: operations['getCsrfToken'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/forgot-password': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Forgot password
     * @description Same empty 202 whether an address exists or not. Send a single-use link if eligible.
     */
    post: operations['forgotPassword'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/google/callback': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Finish google sign in
     * @description Validate code and state on success. Redirect linked users, new users and collisions to separate local routes. On error or denial redirect to the login error page. No automatic linking.
     */
    get: operations['finishGoogleSignIn'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/google/link': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Link google
     * @description Require fresh proof of the matching existing account and unused pending Google transaction. Consume once. Keep userId.
     */
    post: operations['linkGoogle'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/google/register': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Register google
     * @description Create only for a new identity with pending transaction. Verified Google email returns Onboarding and session, otherwise VerifyEmail.
     */
    post: operations['registerGoogle'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/google/start': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Start google sign in
     * @description Start a browser-bound OIDC flow with state, nonce and PKCE. Only configured redirect URIs.
     */
    get: operations['startGoogleSignIn'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/login': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Login
     * @description Issue session cookie. Never expose lock details. Also verifies the existing account before A15.
     */
    post: operations['login'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/logout': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Logout
     * @description Invalidate session, release own device grant and close streams. Clear cookies and private caches.
     */
    post: operations['logout'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/register': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Register
     * @description Create Learner. Return VerifyEmail and send one-use verification link. Unique immutable handle and publicCode.
     */
    post: operations['register'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/resend-confirmation': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Resend confirmation
     * @description Return the same empty 202 even when no verification email is required.
     */
    post: operations['resendConfirmation'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/auth/reset-password': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Reset password
     * @description Consume a one-use reset token and revoke prior sessions.
     */
    post: operations['resetPassword'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/classes': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List classes
     * @description Discover visible approved classes. No join codes or student list.
     */
    get: operations['listClasses'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/classes/{classId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get class
     * @description Public detail. Enrollment is null for guests. Actions are computed from current state, never include join secret.
     */
    get: operations['getClass'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/classes/{classId}/enrollments': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Enroll
     * @description Open gate only. Direct and valid Code return 201 Active. Approval returns 202 Pending. Never accept a client-selected policy.
     */
    post: operations['enroll'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/classes/{classId}/leave': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Leave class
     * @description Explicit progress reset confirmation and exact enrollment stamp. Clear progress, revoke prior attempts, return Left. A voluntary rejoin starts at zero.
     */
    post: operations['leaveClass'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/classes/{classId}/lessons/{lessonId}/comments': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List comments
     * @description Same lesson only. Keep thread shape but redact hidden and deleted bodies.
     */
    get: operations['listComments'];
    put?: never;
    /**
     * Post comment
     * @description Only a root student post can set isQuestion=true. Parent must belong to this lesson. Replies trigger in-app notifications.
     */
    post: operations['postComment'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/classes/{classId}/lessons/{lessonId}/comments/{commentId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post?: never;
    /**
     * Delete comment
     * @description Author with current access only. Tombstone and preserve replies. Require quoted stamp.
     */
    delete: operations['deleteComment'];
    options?: never;
    head?: never;
    /**
     * Edit comment
     * @description Author with current lesson access, visible comment only. Preserve question status.
     */
    patch: operations['editComment'];
    trace?: never;
  };
  '/api/v2/classes/{classId}/lessons/{lessonId}/comments/{commentId}/hide': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Hide comment
     * @description Class owner or authorized moderator. Retain thread and audit reason.
     */
    post: operations['hideComment'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/classes/{classId}/progress': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get class progress
     * @description All available lessons in display order. Any lesson may open. No previous-lesson gate or timer. Keep completed credits across new versions.
     */
    get: operations['getClassProgress'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/dictionary': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Search dictionary
     * @description Search approved words by English or Vietnamese. Default EnVi. Deduplicate results by wordId.
     */
    get: operations['searchDictionary'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/dictionary/affixes': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List affixes
     * @description Filter published prefixes and suffixes.
     */
    get: operations['listAffixes'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/dictionary/affixes/{affixId}/words': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get affix words
     * @description Only published entries linked to the affix.
     */
    get: operations['getAffixWords'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/dictionary/audio/{assetId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get dictionary audio
     * @description Only Ready Audio linked to a public word or IPA sound. Otherwise 404.
     */
    get: operations['getDictionaryAudio'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/dictionary/irregular-verbs': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List irregular verbs
     * @description Return published infinitive, variant past forms and meaning.
     */
    get: operations['listIrregularVerbs'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/dictionary/words/{wordId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get word
     * @description Return all published senses grouped by part of speech, both pronunciations, forms, family, collocations and affixes.
     */
    get: operations['getWord'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/leaderboard': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get leaderboard
     * @description Week starts Monday or Month starts on day one at midnight UTC+7. Visible active Learners only. Equal points share rank.
     */
    get: operations['getLeaderboard'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/lessons': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List lessons
     * @description Discover available self-study lessons, including free study outside the plan. Filter to valid modes.
     */
    get: operations['listLessons'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get session
     * @description Read current authority, onboarding flag and nextStep. Never infer current role from cached profile data.
     */
    get: operations['getSession'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    /**
     * Patch profile
     * @description Only displayName and avatarUrl may change. Null removes avatar. Reject handle and publicCode writes.
     */
    patch: operations['patchProfile'];
    trace?: never;
  };
  '/api/v2/me/cards': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List cards
     * @description One row per deck card even for identical words. Due filter excludes paused cards.
     */
    get: operations['listCards'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/cards/{cardId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    /**
     * Pause card
     * @description Pause or resume only the addressed card.
     */
    patch: operations['pauseCard'];
    trace?: never;
  };
  '/api/v2/me/cards/{cardId}/reviews': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Review card
     * @description Check active study device and old dueAt. Schedule only this card. Award 2 once per due cycle, including Again. Early review earns zero.
     */
    post: operations['reviewCard'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/check-ins': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Check in
     * @description Lock learner and UTC+7 day. Reject a stale expectedDate. First tap awards 15 and also 50 if non-empty eligible schedule already complete. Never backfill.
     */
    post: operations['checkIn'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/conversations': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List conversations
     * @description Accepted pairs only, newest activity first. Hide both directions on removal or block.
     */
    get: operations['listConversations'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/conversations/{otherId}/messages': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List messages
     * @description Accepted pair only. Return newest first. Restore history only after re-acceptance. No read receipts.
     */
    get: operations['listMessages'];
    put?: never;
    /**
     * Send message
     * @description Accepted pair only at commit and delivery. Plain text and emoji only. clientId equals Idempotency-Key. No attachments.
     */
    post: operations['sendMessage'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/day': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get day
     * @description Read server date, streak and both award flags without mutation. Include completed-ahead tasks even for a finished plan.
     */
    get: operations['getDay'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/decks': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List decks
     * @description Private decks and independent due counts.
     */
    get: operations['listDecks'];
    put?: never;
    /**
     * Create deck
     * @description Create a private vocabulary collection.
     */
    post: operations['createDeck'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/decks/{deckId}/cards': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Save card
     * @description Save all senses via wordId or create a custom pair. Existing same-deck word returns 200. New deck means new independent card.
     */
    post: operations['saveCard'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/decks/{deckId}/cards/{cardId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post?: never;
    /**
     * Remove card
     * @description Require If-Match. Recheck last copy under lock and require confirmLastCard=true if last. Delete only this card and its schedule.
     */
    delete: operations['removeCard'];
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/enrollments': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List enrollments
     * @description Only current user's own memberships and pending requests.
     */
    get: operations['listEnrollments'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/events': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Subscribe events
     * @description SSE on current session. Each data payload is LiveEvent JSON. Resume with Last-Event-ID. Re-check access on replay and disconnect on expiry.
     */
    get: operations['subscribeEvents'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/friendships': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List friendships
     * @description Current user only. Incoming or Outgoing for requests.
     */
    get: operations['listFriendships'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/friendships/{otherId}/actions': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Change friendship
     * @description Recipient accepts or declines. Sender cancels. Either side can unfriend or block. Only blocker unblocks. Never auto-reconnect.
     */
    post: operations['changeFriendship'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/friendships/{otherId}/requests': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Request friendship
     * @description Reject self and block. Existing pending request returns 200. New request returns 201.
     */
    post: operations['requestFriendship'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/lesson-progress': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List lesson progress
     * @description Class scores are null. Scope class history to current enrollment.
     */
    get: operations['listLessonProgress'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/notifications': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List notifications
     * @description In-app only. Hide previews and targets for revoked relations.
     */
    get: operations['listNotifications'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/notifications/{notificationId}/read': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Read notification
     * @description Mark own notification read. Never notify the message sender.
     */
    post: operations['readNotification'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/planning-options': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get planning options
     * @description Current available levels, valid higher targets and server minutes. Initial options 30, 60 and 120.
     */
    get: operations['getPlanningOptions'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/plans': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Create plan
     * @description Exactly three setup choices. Validate P12, start above currentLevel, pack whole lessons, preserve today, overdue and completed tasks. Replan tomorrow with stamp.
     */
    post: operations['createPlan'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/plans/{planId}/finish': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Finish plan
     * @description All remaining eligible tasks must be completed. Preserve future study dates, access to reviews and current CEFR.
     */
    post: operations['finishPlan'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/preferences': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get preferences
     * @description Preferences are null before successful planning.
     */
    get: operations['getPreferences'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    /**
     * Patch preferences
     * @description Only post-setup preferences. Opt-out removes rank without changing XP. Use P07 to change the plan.
     */
    patch: operations['patchPreferences'];
    trace?: never;
  };
  '/api/v2/me/study-device/claim': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Claim study device
     * @description Acquire or refresh a 120-second lease for the same device. Another device gets a one-use transferToken with 409.
     */
    post: operations['claimStudyDevice'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/study-device/release': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Release study device
     * @description Only release matching lease. Closing a single tab must not stop another active tab.
     */
    post: operations['releaseStudyDevice'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/study-device/transfer': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Transfer study device
     * @description Explicit user consent. Consume token against current lease atomically. Invalidate old device, notify S11, preserve submitted work.
     */
    post: operations['transferStudyDevice'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/tasks': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List tasks
     * @description Include early completions, original dates and replacement lineage. Totals before pagination exclude cancelled and exempt tasks.
     */
    get: operations['listTasks'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/teacher-application': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get teacher application
     * @description Own application only. Null before submission.
     */
    get: operations['getTeacherApplication'];
    put?: never;
    /**
     * Submit teacher application
     * @description Education, biography and one or more owned Ready credential images. First submit requires null stamp, resubmit requires latest stamp.
     */
    post: operations['submitTeacherApplication'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/me/xp': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get xp
     * @description Return lifetime total and level 1 + floor(totalXp / 200). Entries only for requested server date, default today.
     */
    get: operations['getXp'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/paths': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List paths
     * @description Published versions only. Count approved words by distinct wordId, not raw spreadsheet rows.
     */
    get: operations['listPaths'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/paths/{pathId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get path
     * @description Ordered groups and lessons for a pinned version. Expose no answer keys.
     */
    get: operations['getPath'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/paths/{pathId}/vocabulary': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get vocabulary progress
     * @description One item per level and wordId, share progress across topics within that level. Whole word complete only when all assigned levels complete.
     */
    get: operations['getVocabularyProgress'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/people': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Find person
     * @description Exact immutable @handle or publicCode preserving leading zeros. Never search email.
     */
    get: operations['findPerson'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/sounds': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List sounds
     * @description IPA chart by accent. Learner microphone recordings remain local, never uploaded or graded.
     */
    get: operations['listSounds'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/studio/assets': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Upload asset
     * @description File part plus kind and purpose. Credential is private image, teaching video is local video, dictionary and IPA require Audio. No local learner recordings.
     */
    post: operations['uploadAsset'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/studio/assets/{assetId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get asset status
     * @description Owner or authorized reviewer only. No physical paths or storage keys.
     */
    get: operations['getAssetStatus'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/studio/lessons': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List studio lessons
     * @description Scope by owner or admin editorial permission. Include version references to resume work.
     */
    get: operations['listStudioLessons'];
    put?: never;
    /**
     * Create lesson
     * @description Class requires classId and teacher ownership or editorial rights. Self-study requires Admin content rights.
     */
    post: operations['createLesson'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/studio/lessons/{lessonId}/drafts': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Create draft
     * @description Never edit Live. At most one draft for this lesson.
     */
    post: operations['createDraft'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/studio/lessons/{lessonId}/versions/{versionId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Preview draft
     * @description Return answer keys only to authorized author or reviewer. Never reuse this representation for L02.
     */
    get: operations['previewDraft'];
    /**
     * Replace draft
     * @description Full ordered draft replacement with version stamp. Markdown documents and uploaded Video blocks. Teacher cannot use external video URLs.
     */
    put: operations['replaceDraft'];
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/studio/lessons/{lessonId}/versions/{versionId}/publish': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Publish lesson
     * @description Validate content and Ready assets. Retire previous Live atomically. Self-study publishers may publish own drafts. An approved class needs no new class review.
     */
    post: operations['publishLesson'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher-applications/{userId}/credentials/{assetId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get credential image
     * @description Owner or authorized reviewer of this application. Private no-store. Verify exact application and asset association.
     */
    get: operations['getCredentialImage'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/classes': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List managed classes
     * @description Own classes including hidden and draft records.
     */
    get: operations['listManagedClasses'];
    put?: never;
    /**
     * Create class
     * @description Create closed draft. No enrollment before Admin approval.
     */
    post: operations['createClass'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/classes/{classId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    /**
     * Patch class
     * @description Update provided fields only. Changing join policy never discloses an existing secret.
     */
    patch: operations['patchClass'];
    trace?: never;
  };
  '/api/v2/teacher/classes/{classId}/enrollment-requests': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List enrollment requests
     * @description Pending requests only, in request order.
     */
    get: operations['listEnrollmentRequests'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/classes/{classId}/gate': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    /**
     * Set class gate
     * @description Open only after approval. Code policy needs issued code. Closing registration preserves existing access.
     */
    put: operations['setClassGate'];
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/classes/{classId}/join-code': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Issue class code
     * @description Create or rotate for Code policy. Old code immediately invalid. Secret only in this authorized response.
     */
    post: operations['issueClassCode'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/classes/{classId}/learners': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List class learners
     * @description Only learner name, avatar, scoped progress and last class activity plus identifiers and stamp.
     */
    get: operations['listClassLearners'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/classes/{classId}/learners/{learnerId}/decisions': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Decide enrollment
     * @description Approve or reject pending. Remove revokes access but preserves progress. AllowRejoin permits future enrollment, never restores access by itself.
     */
    post: operations['decideEnrollment'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/classes/{classId}/sections': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Add section
     * @description Ordered organizational section. No progression gate or XP.
     */
    post: operations['addSection'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/classes/{classId}/submissions': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    /**
     * Submit class
     * @description Draft or Returned only. Create a new review round, retaining history. Exactly one isCurrent.
     */
    post: operations['submitClass'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teacher/dashboard': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get teacher dashboard
     * @description Distinct active learners overall. Mean of current student percentages per class. Count marked unanswered root questions only.
     */
    get: operations['getTeacherDashboard'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teachers': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List teachers
     * @description Discover active approved teachers. No credential evidence or email.
     */
    get: operations['listTeachers'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/teachers/{teacherId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * Get teacher
     * @description Public profile. Fetch C03 with teacherId for classes.
     */
    get: operations['getTeacher'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v2/topics': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    /**
     * List topics
     * @description Ordered by sortNo then topicId. Reject cyclic movements at M17.
     */
    get: operations['listTopics'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
}
export type webhooks = Record<string, never>;
export interface components {
  schemas: {
    AbandonAction: {
      endReason?: string;
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Abandon';
    };
    /** @enum {string} */
    Accent: 'US' | 'UK';
    AccessChangedEvent: {
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'AccessChanged';
      message: null;
      notification: null;
      occurredAt: components['schemas']['Instant'];
      otherId: null;
    };
    Account: {
      accountKind: components['schemas']['Role'];
      displayName: components['schemas']['DisplayName'];
      groupIds: components['schemas']['Id'][];
      handle: components['schemas']['Handle'];
      publicCode: components['schemas']['PublicCode'];
      stamp: components['schemas']['Stamp'];
      state: components['schemas']['AccountState'];
      userId: components['schemas']['UserId'];
    };
    AccountPage: {
      items: components['schemas']['Account'][];
      nextCursor: string | null;
    };
    /** @enum {string} */
    AccountState: 'Active' | 'Suspended' | 'Closed';
    AccountStateInput: {
      expectedStamp: components['schemas']['Stamp'];
      reason: string;
      state: components['schemas']['AccountState'];
    };
    ActionInput:
      | components['schemas']['NavigateAction']
      | components['schemas']['AnswerTextAction']
      | components['schemas']['AnswerChoiceAction']
      | components['schemas']['HintAction']
      | components['schemas']['RevealAction']
      | components['schemas']['ProgressAction']
      | components['schemas']['PauseAction']
      | components['schemas']['ResumeAction']
      | components['schemas']['CompleteAction']
      | components['schemas']['AbandonAction'];
    ActiveEnrollment: {
      classId: components['schemas']['Id'];
      endedAt: components['schemas']['Instant'] | null;
      enrollmentId: components['schemas']['Id'];
      joinedAt: components['schemas']['Instant'];
      learnerId: components['schemas']['UserId'];
      stamp: components['schemas']['Stamp'];
      /** @constant */
      state: 'Active';
    };
    AddComment: {
      body: components['schemas']['CommentText'];
      isQuestion?: boolean;
      parentId?: components['schemas']['Id'];
    };
    /** @description Null indicates missing permission. A visible zero is 0. Filter the date interval only for learning. */
    AdminDashboard: {
      learning: components['schemas']['LearningStats'] | null;
      pendingClassReviews: number | null;
      pendingTeacherApplications: number | null;
    };
    Affix: {
      affixId: components['schemas']['Id'];
      form: string;
      kind: components['schemas']['AffixKind'];
      meaningVi: string;
    };
    /** @enum {string} */
    AffixKind: 'Prefix' | 'Suffix';
    AffixPage: {
      items: components['schemas']['Affix'][];
      nextCursor: string | null;
    };
    AnswerChoiceAction: {
      blockId: components['schemas']['Id'];
      choiceNo: number;
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Answer';
    };
    AnswerTextAction: {
      answerText: string;
      blockId: components['schemas']['Id'];
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Answer';
    };
    /** @description Private profile for the owner and authorized reviewers. Never include credential IDs in public cards. */
    Application: {
      avatarUrl: string | null;
      bio: components['schemas']['Bio'];
      credentialAssetIds: components['schemas']['Id'][];
      decidedAt: components['schemas']['Instant'] | null;
      displayName: components['schemas']['DisplayName'];
      education: components['schemas']['Education'];
      reason: string | null;
      stamp: components['schemas']['Stamp'];
      state: components['schemas']['ApplicationState'];
      userId: components['schemas']['UserId'];
    };
    ApplicationPage: {
      items: components['schemas']['Application'][];
      nextCursor: string | null;
    };
    ApplicationResult: {
      application: components['schemas']['Application'] | null;
    };
    /** @enum {string} */
    ApplicationState: 'Pending' | 'Active' | 'Rejected' | 'Suspended';
    ApproveRow: {
      /** @constant */
      decision: 'Approve';
      expectedStamp: components['schemas']['Stamp'];
      level: components['schemas']['Level'];
      topicIds: components['schemas']['IdList'];
      wordId: components['schemas']['Id'];
    };
    Asset: {
      assetId: components['schemas']['Id'];
      durationMs: number | null;
      kind: components['schemas']['AssetKind'];
      purpose: components['schemas']['AssetPurpose'];
      state: components['schemas']['AssetState'];
    };
    /** @enum {string} */
    AssetKind: 'Audio' | 'Image' | 'Video';
    /** @enum {string} */
    AssetPurpose: 'Credential' | 'Lesson' | 'Dictionary' | 'Pronunciation';
    /** @enum {string} */
    AssetState: 'Pending' | 'Ready' | 'Blocked';
    /** @description Null class score and no class grants. canComplete indicates immediate availability. Use server totals, never derive awards from HTTP status. */
    AttemptReceipt: {
      attemptId: components['schemas']['Id'];
      canComplete: boolean;
      completedTaskId: components['schemas']['Id'] | null;
      cursorNo: number;
      feedback: string | null;
      grants: (
        | components['schemas']['LessonEntry']
        | components['schemas']['PerfectEntry']
        | components['schemas']['DailyPlanEntry']
      )[];
      isCorrect: boolean | null;
      lessonId: components['schemas']['Id'];
      scorePct: number | null;
      solution: string | null;
      stamp: components['schemas']['Stamp'];
      state: components['schemas']['AttemptState'];
      versionId: components['schemas']['Id'];
      /** @enum {integer} */
      xpAwarded: 0 | 20 | 30 | 50 | 70 | 80;
    };
    /** @enum {string} */
    AttemptState: 'Active' | 'Paused' | 'Completed' | 'Abandoned';
    AttemptView: {
      attempt: components['schemas']['AttemptReceipt'];
      blocks: components['schemas']['BlockView'][];
      completionRule: components['schemas']['CompletionRule'];
      countsForStudy: boolean;
      endedAt: components['schemas']['Instant'] | null;
      enrollmentId: components['schemas']['Id'] | null;
      intent: components['schemas']['Intent'];
      mode: components['schemas']['Mode'];
      retryOfId: components['schemas']['Id'] | null;
      studyTaskId: components['schemas']['Id'] | null;
      title: string;
    };
    AudioBlockDraft: {
      assetId: components['schemas']['Id'];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Audio';
      required: boolean;
      startMs?: number;
      textEn?: string;
      textVi?: string;
    };
    AuditEntry: {
      action: string;
      actorId: components['schemas']['UserId'];
      eventId: components['schemas']['Id'];
      occurredAt: components['schemas']['Instant'];
      reason: string | null;
      targetId: string;
      targetType: string;
    };
    AuditEntryPage: {
      items: components['schemas']['AuditEntry'][];
      nextCursor: string | null;
    };
    AuthorPreview: {
      draft: components['schemas']['DraftInput'];
      lesson: components['schemas']['Lesson'];
      version: components['schemas']['Version'];
    };
    /** @enum {string} */
    BatchState: 'Processing' | 'Ready' | 'Failed';
    BilingualExample: {
      textEn: string;
      textVi: string | null;
    };
    Bio: string;
    /**
     * @example {
     *       "kind": "Document",
     *       "required": false,
     *       "markdown": "## Cách dùng set\n\nDùng **set** khi đặt một vật vào vị trí cụ thể.\n\n- Ví dụ tiếng Anh\n- Bản dịch tiếng Việt"
     *     }
     */
    BlockDraft:
      | components['schemas']['DocumentBlockDraft']
      | components['schemas']['TextBlockDraft']
      | components['schemas']['VideoBlockDraft']
      | components['schemas']['AudioBlockDraft']
      | components['schemas']['QuizBlockDraft']
      | components['schemas']['TypingBlockDraft']
      | components['schemas']['TranslationBlockDraft']
      | components['schemas']['CardBlockDraft']
      | components['schemas']['SoundBlockDraft'];
    /** @enum {string} */
    BlockKind:
      | 'Document'
      | 'Text'
      | 'Video'
      | 'Audio'
      | 'Quiz'
      | 'Typing'
      | 'Card'
      | 'Sound'
      | 'Translation';
    /** @description Key, explanation, answer text and target-language fields are null until disclosure is permitted. Only submitted answers survive re-authentication. */
    BlockView: {
      answerText: string | null;
      assetId: components['schemas']['Id'] | null;
      blockId: components['schemas']['Id'];
      choiceNo: number | null;
      choices: components['schemas']['Choice'][];
      done: boolean;
      endMs: number | null;
      explanation: string | null;
      hint: string | null;
      isCorrect: boolean | null;
      kind: components['schemas']['BlockKind'];
      markdown: string | null;
      positionMs: number | null;
      required: boolean;
      senseId: components['schemas']['Id'] | null;
      solution: string | null;
      sortNo: number;
      soundId: components['schemas']['Id'] | null;
      startMs: number | null;
      textEn: string | null;
      textVi: string | null;
      tryCount: number;
    };
    Card: {
      cardId: components['schemas']['Id'];
      deckId: components['schemas']['Id'];
      dueAt: components['schemas']['Instant'] | null;
      english: string;
      isLastCopy: boolean;
      isPaused: boolean;
      stage: number;
      stamp: components['schemas']['Stamp'];
      vietnamese: string | null;
      wordId: components['schemas']['Id'] | null;
    };
    CardBlockDraft: {
      assetId?: components['schemas']['Id'];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Card';
      required: boolean;
      senseId: components['schemas']['Id'];
      startMs?: number;
      textEn?: string;
      textVi?: string;
    };
    CardInput:
      | components['schemas']['WordCardInput']
      | components['schemas']['PersonalCardInput'];
    CardPage: {
      items: components['schemas']['Card'][];
      nextCursor: string | null;
    };
    CardReviewInput: {
      expectedStamp: components['schemas']['Stamp'];
      rating: components['schemas']['Rating'];
    };
    CheckInEntry: {
      awardedAt: components['schemas']['Instant'];
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'CheckIn';
      lessonId: null;
      originalGrantId: null;
      /** @constant */
      points: 15;
      studyDate: components['schemas']['Date'];
    };
    CheckInInput: {
      expectedDate: components['schemas']['Date'];
    };
    Choice: {
      choiceNo: number;
      label: string;
    };
    ChoiceDraft: {
      isCorrect: boolean;
      label: string;
    };
    /** @enum {string} */
    ClassAction: 'Enroll' | 'EnterCode' | 'RequestJoin' | 'Leave' | 'Study';
    ClassCard: {
      classId: components['schemas']['Id'];
      description: string;
      joinMode: components['schemas']['JoinMode'];
      learners: number;
      lectures: number;
      lessons: number;
      maxLevel: components['schemas']['Level'];
      minLevel: components['schemas']['Level'];
      questions: number;
      teacherAvatarUrl: string | null;
      teacherId: components['schemas']['UserId'];
      teacherName: components['schemas']['DisplayName'];
      title: string;
      topicName: string;
      videos: number;
    };
    ClassCardPage: {
      items: components['schemas']['ClassCard'][];
      nextCursor: string | null;
    };
    ClassDecision: {
      /** @enum {string} */
      decision: 'Approve' | 'ReturnForRevision';
      expectedStamp: components['schemas']['Stamp'];
      reason?: string;
    };
    ClassDetail: {
      allowedActions: components['schemas']['ClassAction'][];
      classId: components['schemas']['Id'];
      description: string;
      effectiveState: components['schemas']['ClassState'];
      enrollment: components['schemas']['Enrollment'] | null;
      joinMode: components['schemas']['JoinMode'];
      learners: number;
      lectures: number;
      lessons: number;
      maxLevel: components['schemas']['Level'];
      minLevel: components['schemas']['Level'];
      questions: number;
      teacher: components['schemas']['TeacherCard'];
      teacherAvatarUrl: string | null;
      teacherId: components['schemas']['UserId'];
      teacherName: components['schemas']['DisplayName'];
      title: string;
      topicName: string;
      videos: number;
    };
    ClassInput: {
      description: string;
      joinMode: components['schemas']['JoinMode'];
      maxLevel: components['schemas']['Level'];
      minLevel: components['schemas']['Level'];
      title: string;
      topicId: components['schemas']['Id'];
    };
    ClassLesson: {
      completedVersionId: components['schemas']['Id'] | null;
      cursorNo: number | null;
      firstCompletedAt: components['schemas']['Instant'] | null;
      hasNewVersion: boolean;
      lastActivityAt: components['schemas']['Instant'] | null;
      lastAttemptId: components['schemas']['Id'] | null;
      lastOpenedVersionId: components['schemas']['Id'] | null;
      lastVersionId: components['schemas']['Id'] | null;
      lessonId: components['schemas']['Id'];
      sectionKey: string | null;
      sectionSortNo: number | null;
      sectionTitle: string | null;
      sortNo: number;
      title: string;
      versionId: components['schemas']['Id'];
    };
    ClassPatch: {
      description?: string;
      expectedStamp: components['schemas']['Stamp'];
      joinMode?: components['schemas']['JoinMode'];
      maxLevel?: components['schemas']['Level'];
      minLevel?: components['schemas']['Level'];
      title?: string;
      topicId?: components['schemas']['Id'];
    };
    /** @description Percent = completed available lessons / available lessons × 100, zero for empty. Fully manual and unordered. */
    ClassProgress: {
      classId: components['schemas']['Id'];
      completed: number;
      enrollmentId: components['schemas']['Id'];
      latestLessonId: components['schemas']['Id'] | null;
      lessons: components['schemas']['ClassLesson'][];
      percent: number;
      total: number;
    };
    /** @enum {string} */
    ClassState:
      | 'Draft'
      | 'Pending'
      | 'Returned'
      | 'Open'
      | 'Closed'
      | 'Hidden'
      | 'Archived';
    ClassStats: {
      assignedLessons: number;
      classId: components['schemas']['Id'];
      completedLessons: number;
      effectiveState: components['schemas']['ClassState'];
      learnerCount: number;
      progressPct: number;
      title: string;
      unansweredCount: number;
    };
    ClassVisibility: {
      expectedStamp: components['schemas']['Stamp'];
      hidden: boolean;
      reason: string;
    };
    /** @enum {string} */
    Collection: 'Oxford3000' | 'Oxford5000';
    Collocation: {
      senseId: components['schemas']['Id'] | null;
      textEn: string;
      textVi: string | null;
      wordId: components['schemas']['Id'] | null;
    };
    /** @description Question flag is reserved for learner root posts. Redact hidden/deleted bodies and preserve the response tree. */
    Comment: {
      allowedActions: components['schemas']['CommentAction'][];
      authorId: components['schemas']['UserId'];
      authorName: components['schemas']['DisplayName'];
      body: components['schemas']['CommentText'] | null;
      commentId: components['schemas']['Id'];
      createdAt: components['schemas']['Instant'];
      editedAt: components['schemas']['Instant'] | null;
      isQuestion: boolean;
      parentId: components['schemas']['Id'] | null;
      stamp: components['schemas']['Stamp'];
      /** @enum {string} */
      state: 'Visible' | 'Hidden' | 'Deleted';
    };
    /** @enum {string} */
    CommentAction: 'Reply' | 'Edit' | 'Delete' | 'Hide';
    CommentPage: {
      items: components['schemas']['Comment'][];
      nextCursor: string | null;
    };
    CommentText: string;
    CompleteAction: {
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Complete';
    };
    /** @enum {string} */
    CompletionRule: 'Manual' | 'AllRequired' | 'CardsOrQuiz';
    Conversation: {
      lastMessage: components['schemas']['Message'] | null;
      other: components['schemas']['PublicPerson'];
    };
    ConversationHiddenEvent: {
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'ConversationHidden';
      message: null;
      notification: null;
      occurredAt: components['schemas']['Instant'];
      otherId: components['schemas']['UserId'];
    };
    ConversationPage: {
      items: components['schemas']['Conversation'][];
      nextCursor: string | null;
    };
    DailyPlanEntry: {
      awardedAt: components['schemas']['Instant'];
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'DailyPlan';
      lessonId: null;
      originalGrantId: null;
      /** @constant */
      points: 50;
      studyDate: components['schemas']['Date'];
    };
    /**
     * Format: date
     * @description Calendar date at UTC+07:00. Ranges include from and exclude to.
     */
    Date: string;
    Day: {
      checkedInAt: components['schemas']['Instant'] | null;
      checkInAwarded: boolean;
      dailyPlanAwarded: boolean;
      plan: components['schemas']['Plan'] | null;
      streakDays: number;
      studyDate: components['schemas']['Date'];
      tasks: components['schemas']['Task'][];
      upcomingPlan: components['schemas']['Plan'] | null;
      /** @constant */
      utcOffset: '+07:00';
    };
    /** @description CheckIn and optionally DailyPlan. xpAwarded equals sum of grants. A duplicate intent with the same key replays the original receipt. */
    DayReceipt: {
      day: components['schemas']['Day'];
      grants: (
        | components['schemas']['CheckInEntry']
        | components['schemas']['DailyPlanEntry']
      )[];
      /** @enum {integer} */
      xpAwarded: 0 | 15 | 65;
    };
    Deck: {
      cardCount: number;
      deckId: components['schemas']['Id'];
      dueCount: number;
      title: string;
    };
    DeckInput: {
      title: string;
    };
    DeckPage: {
      items: components['schemas']['Deck'][];
      nextCursor: string | null;
    };
    Difficulty: number;
    /** @enum {string} */
    Direction: 'EnVi' | 'ViEn';
    DisplayName: string;
    DocumentBlockDraft: {
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Document';
      markdown: string;
      required: boolean;
      startMs?: number;
    };
    /** @description Array order is presentation order. For classes use Manual with Document, Video and Quiz only. Validate assets and structure before publication. */
    DraftInput: {
      blocks: components['schemas']['BlockDraft'][];
      cefr: components['schemas']['Level'];
      completionRule: components['schemas']['CompletionRule'];
      minutes: number;
      sourceName?: string;
      sourcePublishedAt?: components['schemas']['Instant'];
      sourceUrl?: string;
      title: string;
      topicIds: components['schemas']['Id'][];
    };
    DraftUpdate: {
      blocks: components['schemas']['BlockDraft'][];
      cefr: components['schemas']['Level'];
      completionRule: components['schemas']['CompletionRule'];
      expectedStamp: components['schemas']['Stamp'];
      minutes: number;
      sourceName?: string;
      sourcePublishedAt?: components['schemas']['Instant'];
      sourceUrl?: string;
      title: string;
      topicIds: components['schemas']['Id'][];
    };
    DueReviewEntry: {
      awardedAt: components['schemas']['Instant'];
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'DueReview';
      lessonId: null;
      originalGrantId: null;
      /** @constant */
      points: 2;
      studyDate: components['schemas']['Date'];
    };
    EditComment: {
      body: components['schemas']['CommentText'];
      expectedStamp: components['schemas']['Stamp'];
    };
    Education: string;
    /** Format: email */
    Email: string;
    EmailInput: {
      email: components['schemas']['Email'];
    };
    Empty: Record<string, never>;
    /** @description Only Code accepts and requires code. Direct and Approval require an empty object. */
    EnrollInput: {
      code?: string;
    };
    Enrollment: {
      classId: components['schemas']['Id'];
      endedAt: components['schemas']['Instant'] | null;
      enrollmentId: components['schemas']['Id'];
      joinedAt: components['schemas']['Instant'] | null;
      learnerId: components['schemas']['UserId'];
      stamp: components['schemas']['Stamp'];
      state: components['schemas']['EnrollmentState'];
    };
    EnrollmentDecision: {
      /** @enum {string} */
      action: 'Approve' | 'Reject' | 'Remove' | 'AllowRejoin';
      expectedStamp: components['schemas']['Stamp'];
      reason?: string;
    };
    EnrollmentPage: {
      items: components['schemas']['Enrollment'][];
      nextCursor: string | null;
    };
    /** @enum {string} */
    EnrollmentState: 'Active' | 'Pending' | 'Rejected' | 'Removed' | 'Left';
    FamilyGroup: {
      partOfSpeech: string;
      words: components['schemas']['RelatedWord'][];
    };
    /** @description Property path to messages. Empty object for non-field errors. */
    FieldErrors: {
      [key: string]: string[];
    };
    FileUpload: {
      /** Format: binary */
      file: string;
      kind: components['schemas']['AssetKind'];
      purpose: components['schemas']['AssetPurpose'];
    };
    /** @enum {string} */
    FriendAction:
      | 'Accept'
      | 'Decline'
      | 'Cancel'
      | 'Unfriend'
      | 'Block'
      | 'Unblock';
    /** @enum {string} */
    FriendDirection: 'Incoming' | 'Outgoing';
    Friendship: {
      changedAt: components['schemas']['Instant'];
      other: components['schemas']['PublicPerson'];
      requestedBy: components['schemas']['UserId'];
      stamp: components['schemas']['Stamp'];
      state: components['schemas']['Relationship'];
    };
    FriendshipInput: {
      action: components['schemas']['FriendAction'];
      expectedStamp: components['schemas']['Stamp'];
    };
    FriendshipPage: {
      items: components['schemas']['Friendship'][];
      nextCursor: string | null;
    };
    /** @enum {string} */
    Gate: 'Open' | 'Closed' | 'Hidden' | 'Archived';
    GateInput: {
      expectedStamp: components['schemas']['Stamp'];
      /** @enum {string} */
      gate: 'Open' | 'Closed' | 'Archived';
    };
    GoogleRegistration: {
      displayName: components['schemas']['DisplayName'];
      handle: components['schemas']['Handle'];
    };
    GroupAssignment: {
      expectedStamp: components['schemas']['Stamp'];
      groupIds: components['schemas']['Id'][];
    };
    GroupInput: {
      cefr?: components['schemas']['Level'];
      items: components['schemas']['PathItemInput'][];
      skill?: components['schemas']['Skill'];
      title: string;
      topicId?: components['schemas']['Id'];
    };
    GroupPermissions: {
      name: string;
      permissions: string[];
    };
    GroupUpdate: {
      expectedStamp: components['schemas']['Stamp'];
      name: string;
      permissions: string[];
    };
    Handle: string;
    HintAction: {
      blockId: components['schemas']['Id'];
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Hint';
    };
    /**
     * @description Positive signed Int64 in decimal, at most 9223372036854775807. Never coerce to JS number.
     * @example 9007199254740993
     */
    Id: string;
    IdList: components['schemas']['Id'][];
    ImportInput: {
      collection: components['schemas']['Collection'];
      /** Format: binary */
      file: string;
    };
    /**
     * Format: date-time
     * @description UTC ISO 8601, trailing Z.
     */
    Instant: string;
    /** @enum {string} */
    Intent: 'Study' | 'Practice' | 'Test';
    IrregularVerb: {
      infinitive: string;
      meaningVi: string;
      pastParticiple: string[];
      pastSimple: string[];
      wordId: components['schemas']['Id'];
    };
    IrregularVerbPage: {
      items: components['schemas']['IrregularVerb'][];
      nextCursor: string | null;
    };
    JoinCode: {
      code: string;
      stamp: components['schemas']['Stamp'];
    };
    /** @enum {string} */
    JoinMode: 'Direct' | 'Code' | 'Approval';
    JoinRequest: {
      avatarUrl: string | null;
      displayName: components['schemas']['DisplayName'];
      learnerId: components['schemas']['UserId'];
      requestedAt: components['schemas']['Instant'];
      stamp: components['schemas']['Stamp'];
    };
    JoinRequestPage: {
      items: components['schemas']['JoinRequest'][];
      nextCursor: string | null;
    };
    LearningStats: {
      activeLearners: number;
      checkIns: number;
      completedClassLessons: number;
      completedSelfStudyLessons: number;
      from: components['schemas']['Date'];
      to: components['schemas']['Date'];
    };
    LeaveInput: {
      /** @constant */
      confirmProgressReset: true;
      enrollmentId: components['schemas']['Id'];
      expectedStamp: components['schemas']['Stamp'];
    };
    /** @description Nullable until the corresponding draft or live version exists. Use version identifiers for author preview. */
    Lesson: {
      classId: components['schemas']['Id'] | null;
      draftVersionId: components['schemas']['Id'] | null;
      lessonId: components['schemas']['Id'];
      liveVersionId: components['schemas']['Id'] | null;
      module: components['schemas']['Module'];
      sectionKey: string | null;
      sortNo: number | null;
      stamp: components['schemas']['Stamp'];
      title: string | null;
      visibility: components['schemas']['Visibility'];
    };
    LessonCard: {
      availableModes: components['schemas']['Mode'][];
      cefr: components['schemas']['Level'];
      defaultMode: components['schemas']['Mode'];
      lessonId: components['schemas']['Id'];
      minutes: number;
      module: components['schemas']['Module'];
      title: string;
      topicIds: components['schemas']['Id'][];
    };
    LessonCardPage: {
      items: components['schemas']['LessonCard'][];
      nextCursor: string | null;
    };
    LessonEntry: {
      awardedAt: components['schemas']['Instant'];
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'Lesson';
      lessonId: components['schemas']['Id'];
      originalGrantId: null;
      /** @constant */
      points: 20;
      studyDate: components['schemas']['Date'];
    };
    LessonInput: {
      classId?: components['schemas']['Id'];
      module: components['schemas']['Module'];
      /** Format: uuid */
      sectionKey?: string;
      sortNo?: number;
    };
    LessonPage: {
      items: components['schemas']['Lesson'][];
      nextCursor: string | null;
    };
    LessonProgress: {
      bestScore: number | null;
      enrollmentId: components['schemas']['Id'] | null;
      firstCompletedAt: components['schemas']['Instant'] | null;
      lastActivityAt: components['schemas']['Instant'] | null;
      lastAttemptId: components['schemas']['Id'] | null;
      lessonId: components['schemas']['Id'];
    };
    LessonProgressPage: {
      items: components['schemas']['LessonProgress'][];
      nextCursor: string | null;
    };
    LessonVisibility: {
      expectedStamp: components['schemas']['Stamp'];
      reason: string;
      visibility: components['schemas']['Visibility'];
    };
    /** @enum {string} */
    Level: 'A1' | 'A2' | 'B1' | 'B2' | 'C1' | 'C2';
    LevelStats: {
      completedWordCount: number;
      level: components['schemas']['Level'];
      wordCount: number;
    };
    /** @default 20 */
    Limit: number;
    /**
     * @example {
     *       "eventId": "3012",
     *       "kind": "MessageCreated",
     *       "occurredAt": "2026-12-18T05:00:00Z",
     *       "otherId": "14a857ce-e204-41fe-b155-5e414418c411",
     *       "message": {
     *         "messageId": "901",
     *         "senderId": "14a857ce-e204-41fe-b155-5e414418c411",
     *         "clientId": "f9c06d8c-64cc-4814-ae96-934ddd2fb20b",
     *         "body": "Tối nay cùng ôn từ nhé 👋",
     *         "sentAt": "2026-12-18T05:00:00Z"
     *       },
     *       "notification": null
     *     }
     */
    LiveEvent:
      | components['schemas']['MessageCreatedEvent']
      | components['schemas']['ConversationHiddenEvent']
      | components['schemas']['NotificationCreatedEvent']
      | components['schemas']['AccessChangedEvent'];
    /** @description Sign in by verified email. Never send role, identity override or demo headers. */
    LoginInput: {
      email: components['schemas']['Email'];
      password: components['schemas']['Password'];
      rememberMe?: boolean;
    };
    ManagedClass: {
      classId: components['schemas']['Id'];
      currentReview: components['schemas']['ReviewRound'] | null;
      description: string;
      effectiveState: components['schemas']['ClassState'];
      gate: components['schemas']['Gate'];
      hasJoinCode: boolean;
      joinMode: components['schemas']['JoinMode'];
      learners: number;
      lectures: number;
      lessons: number;
      maxLevel: components['schemas']['Level'];
      minLevel: components['schemas']['Level'];
      questions: number;
      sections: components['schemas']['Section'][];
      stamp: components['schemas']['Stamp'];
      teacherAvatarUrl: string | null;
      teacherId: components['schemas']['UserId'];
      teacherName: components['schemas']['DisplayName'];
      title: string;
      topicId: components['schemas']['Id'];
      topicName: string;
      videos: number;
    };
    ManagedClassPage: {
      items: components['schemas']['ManagedClass'][];
      nextCursor: string | null;
    };
    Message: {
      body: components['schemas']['MessageText'];
      /** Format: uuid */
      clientId: string;
      messageId: components['schemas']['Id'];
      senderId: components['schemas']['UserId'];
      sentAt: components['schemas']['Instant'];
    };
    MessageCreatedEvent: {
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'MessageCreated';
      message: components['schemas']['Message'];
      notification: null;
      occurredAt: components['schemas']['Instant'];
      otherId: components['schemas']['UserId'];
    };
    MessageInput: {
      body: components['schemas']['MessageText'];
    };
    MessagePage: {
      items: components['schemas']['Message'][];
      nextCursor: string | null;
    };
    MessageText: string;
    MinuteOptions: number[];
    /** @enum {string} */
    Mode:
      | 'Standard'
      | 'Typing'
      | 'Dictation'
      | 'Shadowing'
      | 'Flashcards'
      | 'Deep'
      | 'Quiz'
      | 'ListenSpeak'
      | 'ViEn'
      | 'EnVi'
      | 'Read';
    /** @enum {string} */
    Module:
      | 'Typing'
      | 'Vocab'
      | 'Grammar'
      | 'Pronounce'
      | 'Sentence'
      | 'Passage'
      | 'News'
      | 'Video'
      | 'Class';
    NavigateAction: {
      blockId: components['schemas']['Id'];
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Navigate';
    };
    /** @enum {string} */
    NextStep: 'VerifyEmail' | 'Onboarding' | 'Learn' | 'Teach' | 'Admin';
    /** @description Private readAt belongs only to the notification owner. No message read receipts. */
    Notification: {
      createdAt: components['schemas']['Instant'];
      kind: components['schemas']['NotificationKind'];
      notificationId: components['schemas']['Id'];
      readAt: components['schemas']['Instant'] | null;
      targetId: string;
      targetType: string;
      title: string;
    };
    NotificationCreatedEvent: {
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'NotificationCreated';
      message: null;
      notification: components['schemas']['Notification'];
      occurredAt: components['schemas']['Instant'];
      otherId: null;
    };
    /** @enum {string} */
    NotificationKind: 'ClassReview' | 'Reply' | 'Friendship' | 'Message';
    NotificationPage: {
      items: components['schemas']['Notification'][];
      nextCursor: string | null;
    };
    /** Format: password */
    Password: string;
    Path: {
      accent: components['schemas']['Accent'] | null;
      kind: components['schemas']['PathKind'];
      lessonCount: number;
      maxLevel: components['schemas']['Level'];
      minLevel: components['schemas']['Level'];
      pathId: components['schemas']['Id'];
      /** Format: uuid */
      pathKey: string;
      title: string;
      topicId: components['schemas']['Id'] | null;
      versionNo: number;
      vocabulary: components['schemas']['VocabularyStats'] | null;
    };
    PathDetail: {
      accent: components['schemas']['Accent'] | null;
      groups: components['schemas']['PathGroup'][];
      kind: components['schemas']['PathKind'];
      lessonCount: number;
      maxLevel: components['schemas']['Level'];
      minLevel: components['schemas']['Level'];
      pathId: components['schemas']['Id'];
      /** Format: uuid */
      pathKey: string;
      title: string;
      topicId: components['schemas']['Id'] | null;
      versionNo: number;
      vocabulary: components['schemas']['VocabularyStats'] | null;
    };
    PathGroup: {
      groupId: components['schemas']['Id'];
      items: components['schemas']['PathItem'][];
      sortNo: number;
      title: string;
    };
    PathInput: {
      accent?: components['schemas']['Accent'];
      code: string;
      extendsPathId?: components['schemas']['Id'];
      groups: components['schemas']['GroupInput'][];
      kind: components['schemas']['PathKind'];
      maxLevel: components['schemas']['Level'];
      minLevel: components['schemas']['Level'];
      /** Format: uuid */
      pathKey?: string;
      title: string;
      topicId?: components['schemas']['Id'];
      vocabularyItems?: components['schemas']['VocabularyItemInput'][];
    };
    PathItem: {
      dayHint: number | null;
      lesson: components['schemas']['LessonCard'];
      sortNo: number;
    };
    PathItemInput: {
      dayHint?: number;
      lessonId: components['schemas']['Id'];
    };
    /** @enum {string} */
    PathKind:
      | 'Level'
      | 'Topic'
      | 'Grammar'
      | 'Core'
      | 'Vocabulary'
      | 'Pronunciation'
      | 'Guided';
    PathPage: {
      items: components['schemas']['Path'][];
      nextCursor: string | null;
    };
    /** @enum {string} */
    PathState: 'Draft' | 'Live' | 'Hidden' | 'Archived';
    PathVersion: {
      accent: components['schemas']['Accent'] | null;
      kind: components['schemas']['PathKind'];
      lessonCount: number;
      maxLevel: components['schemas']['Level'];
      minLevel: components['schemas']['Level'];
      pathId: components['schemas']['Id'];
      /** Format: uuid */
      pathKey: string;
      publishedAt: components['schemas']['Instant'] | null;
      stamp: components['schemas']['Stamp'];
      state: components['schemas']['PathState'];
      title: string;
      topicId: components['schemas']['Id'] | null;
      versionNo: number;
      vocabulary: components['schemas']['VocabularyStats'] | null;
    };
    PauseAction: {
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Pause';
    };
    PauseCardInput: {
      expectedStamp: components['schemas']['Stamp'];
      isPaused: boolean;
    };
    PendingEnrollment: {
      classId: components['schemas']['Id'];
      endedAt: components['schemas']['Instant'] | null;
      enrollmentId: components['schemas']['Id'];
      joinedAt: null;
      learnerId: components['schemas']['UserId'];
      stamp: components['schemas']['Stamp'];
      /** @constant */
      state: 'Pending';
    };
    PerfectEntry: {
      awardedAt: components['schemas']['Instant'];
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'Perfect';
      lessonId: components['schemas']['Id'];
      originalGrantId: null;
      /** @constant */
      points: 10;
      studyDate: components['schemas']['Date'];
    };
    /** @enum {string} */
    Period: 'Week' | 'Month';
    PermissionCatalog: {
      assignablePermissions: string[];
      groups: components['schemas']['PermissionGroup'][];
    };
    PermissionGroup: {
      groupId: components['schemas']['Id'];
      name: string;
      permissions: string[];
      stamp: components['schemas']['Stamp'];
    };
    PersonalCardInput: {
      english: string;
      vietnamese: string;
    };
    Plan: {
      dailyMinutes: number;
      estimatedEndDate: components['schemas']['Date'];
      goalLevel: components['schemas']['Level'];
      pathId: components['schemas']['Id'];
      planId: components['schemas']['Id'];
      scheduledDays: number;
      stamp: components['schemas']['Stamp'];
      startLevel: components['schemas']['Level'];
      startsOn: components['schemas']['Date'];
      state: components['schemas']['PlanState'];
      totalMinutes: number;
    };
    /** @description Omit expectedStamp on setup. On replanning copy upcomingPlan.stamp or, if absent, plan.stamp. No client pathId or dates. */
    PlanInput: {
      currentLevel: components['schemas']['Level'];
      expectedStamp?: components['schemas']['Stamp'];
      minutesPerDay: number;
      targetLevel: components['schemas']['Level'];
    };
    PlanningOptions: {
      currentLevels: components['schemas']['Level'][];
      minutesPerDayOptions: components['schemas']['MinuteOptions'];
      targetsByLevel: components['schemas']['TargetsByLevel'];
    };
    PlanningSettings: {
      minutesPerDayOptions: components['schemas']['MinuteOptions'];
      stamp: components['schemas']['Stamp'];
    };
    PlanningSettingsInput: {
      expectedStamp: components['schemas']['Stamp'];
      minutesPerDayOptions: components['schemas']['MinuteOptions'];
    };
    /** @enum {string} */
    PlanState: 'Scheduled' | 'Active' | 'Replaced' | 'Finished';
    PreferenceResult: {
      preferences: components['schemas']['Preferences'] | null;
    };
    Preferences: {
      accent: components['schemas']['Accent'];
      allowFriendRequests: boolean;
      currentLevel: components['schemas']['Level'];
      inRanking: boolean;
      minutesPerDay: number;
      onboardedAt: components['schemas']['Instant'];
      stamp: components['schemas']['Stamp'];
      targetLevel: components['schemas']['Level'];
      /** @constant */
      utcOffset: '+07:00';
    };
    PreferencesPatch: {
      accent?: components['schemas']['Accent'];
      allowFriendRequests?: boolean;
      expectedStamp: components['schemas']['Stamp'];
      inRanking?: boolean;
    };
    Problem400: {
      /** @enum {string} */
      code: 'request.invalid';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 400;
      title: string;
      traceId: string;
    };
    Problem401: {
      /** @enum {string} */
      code: 'session.expired' | 'auth.invalid_credentials';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 401;
      title: string;
      traceId: string;
    };
    Problem403: {
      /** @enum {string} */
      code:
        | 'platform.forbidden'
        | 'account.email_unverified'
        | 'learner.onboarding_required'
        | 'account.suspended'
        | 'csrf.invalid';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 403;
      title: string;
      traceId: string;
    };
    Problem404: {
      /** @enum {string} */
      code: 'content.not_found';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 404;
      title: string;
      traceId: string;
    };
    /** @description transferToken is required only for learning.device_in_use. A fresh transfer must always be explicitly confirmed. */
    Problem409: {
      /** @enum {string} */
      code:
        | 'resource.changed'
        | 'request.key_conflict'
        | 'day.changed'
        | 'learning.device_in_use'
        | 'learning.transfer_expired'
        | 'account.already_exists'
        | 'auth.link_expired'
        | 'auth.handle_taken'
        | 'deck.last_card_confirmation_required'
        | 'planning.task_replaced'
        | 'class.enrollment_changed'
        | 'learning.active_attempt'
        | 'resource.invalid_state';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 409;
      title: string;
      traceId: string;
      transferToken?: string;
    };
    Problem412: {
      /** @enum {string} */
      code: 'resource.changed';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 412;
      title: string;
      traceId: string;
    };
    Problem413: {
      /** @enum {string} */
      code: 'media.too_large';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 413;
      title: string;
      traceId: string;
    };
    Problem415: {
      /** @enum {string} */
      code: 'media.unsupported';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 415;
      title: string;
      traceId: string;
    };
    Problem416: {
      /** @enum {string} */
      code: 'media.invalid_range';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 416;
      title: string;
      traceId: string;
    };
    Problem422: {
      /** @enum {string} */
      code:
        | 'learning.invalid_mode'
        | 'planning.invalid_task'
        | 'planning.no_matching_path'
        | 'planning.invalid_minutes'
        | 'class.invalid_join_code'
        | 'class.leave_confirmation_required'
        | 'ranking.invalid_period'
        | 'identity.immutable_identifier'
        | 'studio.invalid_asset'
        | 'learning.incomplete'
        | 'validation.failed'
        | 'auth.invalid_token';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 422;
      title: string;
      traceId: string;
    };
    Problem429: {
      /** @enum {string} */
      code: 'rate.limited';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 429;
      title: string;
      traceId: string;
    };
    Problem500: {
      /** @enum {string} */
      code: 'server.unavailable';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 500;
      title: string;
      traceId: string;
    };
    Problem503: {
      /** @enum {string} */
      code: 'server.unavailable';
      errors: components['schemas']['FieldErrors'];
      /** @constant */
      status: 503;
      title: string;
      traceId: string;
    };
    ProfilePatch: {
      avatarUrl?: string | null;
      displayName?: components['schemas']['DisplayName'];
      expectedStamp: components['schemas']['Stamp'];
    };
    ProgressAction: {
      blockId: components['schemas']['Id'];
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Progress';
      positionMs?: number;
    };
    PublicCode: string;
    PublicPerson: {
      avatarUrl: string | null;
      displayName: components['schemas']['DisplayName'];
      handle: components['schemas']['Handle'];
      publicCode: components['schemas']['PublicCode'];
      userId: components['schemas']['UserId'];
    };
    PublicPersonPage: {
      items: components['schemas']['PublicPerson'][];
      nextCursor: string | null;
    };
    PublishPathInput: {
      expectedStamp: components['schemas']['Stamp'];
      /** Format: uuid */
      pathKey: string;
    };
    QuestionPointer: {
      classId: components['schemas']['Id'];
      commentId: components['schemas']['Id'];
      createdAt: components['schemas']['Instant'];
      lessonId: components['schemas']['Id'];
    };
    QuizBlockDraft:
      | components['schemas']['QuizBlockDraftEn']
      | components['schemas']['QuizBlockDraftVi'];
    QuizBlockDraftEn: {
      assetId?: components['schemas']['Id'];
      choices: components['schemas']['ChoiceDraft'][];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Quiz';
      required: boolean;
      startMs?: number;
      textEn: string;
      textVi?: string;
    };
    QuizBlockDraftVi: {
      assetId?: components['schemas']['Id'];
      choices: components['schemas']['ChoiceDraft'][];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Quiz';
      required: boolean;
      startMs?: number;
      textVi: string;
    };
    Rank: {
      avatarUrl: string | null;
      displayName: components['schemas']['DisplayName'];
      isMe: boolean;
      levelNo: number;
      periodXp: number;
      rank: number;
    };
    Ranking: {
      from: components['schemas']['Date'];
      items: components['schemas']['Rank'][];
      nextCursor: string | null;
      period: components['schemas']['Period'];
      to: components['schemas']['Date'];
    };
    /** @enum {string} */
    Rating: 'Again' | 'Hard' | 'Good' | 'Easy';
    Reason: {
      reason: string;
    };
    RegisterInput: {
      displayName: components['schemas']['DisplayName'];
      email: components['schemas']['Email'];
      handle: components['schemas']['Handle'];
      password: components['schemas']['Password'];
    };
    Registration: {
      /** @enum {string} */
      nextStep: 'VerifyEmail' | 'Onboarding';
      userId: components['schemas']['UserId'];
    };
    RejectRow: {
      /** @constant */
      decision: 'Reject';
      expectedStamp: components['schemas']['Stamp'];
    };
    RelatedWord: {
      headword: string;
      meaningVi: string | null;
      wordId: components['schemas']['Id'] | null;
    };
    /** @enum {string} */
    Relationship: 'Pending' | 'Accepted' | 'Declined' | 'Removed' | 'Blocked';
    ReleaseInput: {
      /** Format: uuid */
      leaseId: string;
    };
    ResetInput: {
      password: components['schemas']['Password'];
      token: string;
    };
    ResumeAction: {
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Resume';
    };
    RevealAction: {
      blockId: components['schemas']['Id'];
      expectedStamp: components['schemas']['Stamp'];
      /** @constant */
      kind: 'Reveal';
    };
    ReversalEntry: {
      awardedAt: components['schemas']['Instant'];
      eventId: components['schemas']['Id'];
      /** @constant */
      kind: 'Reversal';
      lessonId: null;
      originalGrantId: components['schemas']['Id'];
      /** @enum {integer} */
      points: -15 | -20 | -10 | -50 | -2;
      studyDate: components['schemas']['Date'];
    };
    /** @description Only due non-paused cards. Deduplicate by card and prior dueAt, even across retries. Ratings include Again. */
    ReviewReceipt: {
      card: components['schemas']['Card'];
      grants: components['schemas']['DueReviewEntry'][];
      reviewId: components['schemas']['Id'];
      /** @enum {integer} */
      xpAwarded: 0 | 2;
    };
    ReviewRound: {
      classId: components['schemas']['Id'];
      decidedAt: components['schemas']['Instant'] | null;
      isCurrent: boolean;
      outcome: components['schemas']['ReviewState'];
      reason: string | null;
      reviewId: components['schemas']['Id'];
      roundNo: number;
      stamp: components['schemas']['Stamp'];
      submittedAt: components['schemas']['Instant'];
    };
    ReviewRoundPage: {
      items: components['schemas']['ReviewRound'][];
      nextCursor: string | null;
    };
    /** @enum {string} */
    ReviewState: 'Pending' | 'Approved' | 'Returned';
    /** @enum {string} */
    Role: 'Learner' | 'Teacher' | 'Admin';
    RosterMember: {
      avatarUrl: string | null;
      completedLessons: number;
      displayName: components['schemas']['DisplayName'];
      lastClassActivityAt: components['schemas']['Instant'] | null;
      learnerId: components['schemas']['UserId'];
      progressPct: number;
      stamp: components['schemas']['Stamp'];
      totalLessons: number;
    };
    RosterMemberPage: {
      items: components['schemas']['RosterMember'][];
      nextCursor: string | null;
    };
    RowDecision:
      | components['schemas']['ApproveRow']
      | components['schemas']['RejectRow'];
    /** @enum {string} */
    RowState: 'Pending' | 'Approved' | 'Rejected';
    Section: {
      classId: components['schemas']['Id'];
      /** Format: uuid */
      sectionKey: string;
      sortNo: number;
      title: string;
    };
    SectionInput: {
      sortNo: number;
      title: string;
    };
    Sense: {
      antonyms: components['schemas']['RelatedWord'][];
      cefr: components['schemas']['Level'] | null;
      definitionEn: string | null;
      examples: components['schemas']['BilingualExample'][];
      explanationVi: string | null;
      meaningVi: string;
      senseId: components['schemas']['Id'];
      synonyms: components['schemas']['RelatedWord'][];
    };
    SenseGroup: {
      partOfSpeech: string;
      senses: components['schemas']['Sense'][];
    };
    /**
     * @example {
     *       "userId": "7a714537-1fbd-49b8-9a3c-f6d3347b7df1",
     *       "handle": "linh",
     *       "publicCode": "00257931",
     *       "displayName": "Linh",
     *       "avatarUrl": null,
     *       "accountKind": "Learner",
     *       "permissions": [],
     *       "emailVerified": true,
     *       "onboardingRequired": true,
     *       "nextStep": "Onboarding",
     *       "stamp": "AAAAAAAABAQ="
     *     }
     */
    Session: {
      accountKind: components['schemas']['Role'];
      avatarUrl: string | null;
      displayName: components['schemas']['DisplayName'];
      emailVerified: boolean;
      handle: components['schemas']['Handle'];
      nextStep: components['schemas']['NextStep'];
      onboardingRequired: boolean;
      permissions: string[];
      publicCode: components['schemas']['PublicCode'];
      stamp: components['schemas']['Stamp'];
      userId: components['schemas']['UserId'];
    };
    /** @enum {string} */
    Skill:
      | 'Typing'
      | 'Vocabulary'
      | 'Grammar'
      | 'Pronunciation'
      | 'Reading'
      | 'Video'
      | 'Mixed';
    Sound: {
      accent: components['schemas']['Accent'];
      audioId: components['schemas']['Id'] | null;
      category: string;
      column: number;
      exampleSenseId: components['schemas']['Id'] | null;
      guideVi: string | null;
      row: number;
      soundId: components['schemas']['Id'];
      symbol: string;
    };
    SoundBlockDraft: {
      assetId?: components['schemas']['Id'];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Sound';
      required: boolean;
      soundId: components['schemas']['Id'];
      startMs?: number;
      textEn?: string;
      textVi?: string;
    };
    SoundList: {
      items: components['schemas']['Sound'][];
    };
    /** @description Opaque version. Copy exactly, never compare lexically. */
    Stamp: string;
    Stamped: {
      expectedStamp: components['schemas']['Stamp'];
    };
    StampedReason: {
      expectedStamp: components['schemas']['Stamp'];
      reason: string;
    };
    /** @description Defaults: Standard, Study, restart=false. Explicit studyTaskId for makeup/advance. Omit for free study. retryOfId opens practice only. */
    StartInput: {
      difficulty?: components['schemas']['Difficulty'];
      expectedStamp?: components['schemas']['Stamp'];
      intent?: components['schemas']['Intent'];
      lessonId: components['schemas']['Id'];
      mode?: components['schemas']['Mode'];
      restart?: boolean;
      retryOfId?: components['schemas']['Id'];
      studyTaskId?: components['schemas']['Id'];
    };
    /** @description Bound to the authenticated browser session, shared across tabs. Refresh every 30 seconds while studying. Expires after 120 seconds without refresh. */
    StudyDevice: {
      expiresAt: components['schemas']['Instant'];
      /** Format: uuid */
      leaseId: string;
    };
    TargetsByLevel: {
      A1?: components['schemas']['Level'][];
      A2?: components['schemas']['Level'][];
      B1?: components['schemas']['Level'][];
      B2?: components['schemas']['Level'][];
      C1?: components['schemas']['Level'][];
      C2?: components['schemas']['Level'][];
    };
    /**
     * @example {
     *       "studyTaskId": "701",
     *       "planId": "70",
     *       "lessonId": "42",
     *       "title": "Hỏi đường",
     *       "studyDate": "2026-12-18",
     *       "sortNo": 1,
     *       "budgetMinutes": 10,
     *       "replacesTaskId": null,
     *       "stamp": "AAAAAAAAB9H=",
     *       "completedAttemptId": "501",
     *       "completedAt": "2026-12-16T13:05:00Z",
     *       "completedOn": "2026-12-16",
     *       "timing": "Early"
     *     }
     */
    Task: {
      budgetMinutes: number;
      completedAt: components['schemas']['Instant'] | null;
      completedAttemptId: components['schemas']['Id'] | null;
      completedOn: components['schemas']['Date'] | null;
      lessonId: components['schemas']['Id'];
      planId: components['schemas']['Id'];
      replacesTaskId: components['schemas']['Id'] | null;
      sortNo: number;
      stamp: components['schemas']['Stamp'];
      studyDate: components['schemas']['Date'];
      studyTaskId: components['schemas']['Id'];
      timing: components['schemas']['Timing'];
      title: string;
    } & (
      | {
          completedAt?: components['schemas']['Instant'];
          completedAttemptId?: components['schemas']['Id'];
          completedOn?: components['schemas']['Date'];
          /** @enum {string} */
          timing?: 'Early' | 'OnTime' | 'Late';
        }
      | {
          completedAt?: null;
          completedAttemptId?: null;
          completedOn?: null;
          /** @enum {string} */
          timing?: 'Overdue' | 'Today' | 'Upcoming' | 'Cancelled' | 'Exempt';
        }
    );
    /** @enum {string} */
    TaskFilter: 'Overdue' | 'Today' | 'Upcoming' | 'Early' | 'Exempt';
    TaskPage: {
      asOf: components['schemas']['Date'];
      completed: number;
      items: components['schemas']['Task'][];
      nextCursor: string | null;
      percent: number;
      total: number;
    };
    TeacherApplicationInput: {
      bio: components['schemas']['Bio'];
      credentialAssetIds: components['schemas']['IdList'];
      education: components['schemas']['Education'];
      expectedStamp: components['schemas']['Stamp'] | null;
    };
    TeacherCard: {
      avatarUrl: string | null;
      bio: string | null;
      displayName: components['schemas']['DisplayName'];
      education: components['schemas']['Education'];
      openClasses: number;
      teacherId: components['schemas']['UserId'];
    };
    TeacherCardPage: {
      items: components['schemas']['TeacherCard'][];
      nextCursor: string | null;
    };
    TeacherDashboard: {
      classCount: number;
      classes: components['schemas']['ClassStats'][];
      learnerCount: number;
      unanswered: components['schemas']['QuestionPointer'][];
      unansweredCount: number;
    };
    TeacherDecision: {
      /** @enum {string} */
      decision: 'Approve' | 'Reject' | 'Suspend' | 'Reinstate';
      expectedStamp: components['schemas']['Stamp'];
      reason?: string;
    };
    TeacherInput: {
      bio: components['schemas']['Bio'];
      displayName: components['schemas']['DisplayName'];
      education: components['schemas']['Education'];
      email: components['schemas']['Email'];
      handle: components['schemas']['Handle'];
    };
    TextBlockDraft:
      | components['schemas']['TextBlockDraftEn']
      | components['schemas']['TextBlockDraftVi'];
    TextBlockDraftEn: {
      assetId?: components['schemas']['Id'];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Text';
      required: boolean;
      startMs?: number;
      textEn: string;
      textVi?: string;
    };
    TextBlockDraftVi: {
      assetId?: components['schemas']['Id'];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Text';
      required: boolean;
      startMs?: number;
      textVi: string;
    };
    /** @enum {string} */
    Timing:
      | 'Overdue'
      | 'Today'
      | 'Upcoming'
      | 'Early'
      | 'OnTime'
      | 'Late'
      | 'Cancelled'
      | 'Exempt';
    Token: {
      token: string;
    };
    Topic: {
      parentId: components['schemas']['Id'] | null;
      slug: string;
      sortNo: number;
      title: string;
      topicId: components['schemas']['Id'];
    };
    TopicInput: {
      parentId?: components['schemas']['Id'];
      slug: string;
      sortNo: number;
      title: string;
    };
    TopicMove: {
      parentId: components['schemas']['Id'] | null;
      sortNo: number;
    };
    TopicPage: {
      items: components['schemas']['Topic'][];
      nextCursor: string | null;
    };
    TransferInput: {
      transferToken: string;
    };
    TranslationBlockDraft: {
      acceptedAnswers?: string[];
      assetId?: components['schemas']['Id'];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Translation';
      required: boolean;
      startMs?: number;
      textEn: string;
      textVi: string;
      unit: components['schemas']['Unit'];
    };
    TypingBlockDraft: {
      acceptedAnswers?: string[];
      assetId?: components['schemas']['Id'];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Typing';
      required: boolean;
      startMs?: number;
      textEn: string;
      textVi: string;
      unit: components['schemas']['Unit'];
    };
    /** @enum {string} */
    Unit: 'Word' | 'Phrase' | 'Sentence' | 'Paragraph';
    /** Format: uuid */
    UserId: string;
    Version: {
      lessonId: components['schemas']['Id'];
      publishedAt: components['schemas']['Instant'] | null;
      stamp: components['schemas']['Stamp'];
      state: components['schemas']['VersionState'];
      versionId: components['schemas']['Id'];
      versionNo: number;
    };
    /** @enum {string} */
    VersionState: 'Draft' | 'Live' | 'Retired' | 'Blocked';
    VideoBlockDraft: {
      assetId: components['schemas']['Id'];
      endMs?: number;
      explanation?: string;
      hint?: string;
      /** @constant */
      kind: 'Video';
      required: boolean;
      startMs?: number;
      textEn?: string;
      textVi?: string;
    };
    /** @enum {string} */
    Visibility: 'Active' | 'Hidden' | 'Archived';
    VocabularyImport: {
      approvedRows: number;
      collection: components['schemas']['Collection'];
      importId: components['schemas']['Id'];
      state: components['schemas']['BatchState'];
      totalRows: number;
    };
    VocabularyImportPage: {
      batch: components['schemas']['VocabularyImport'];
      items: components['schemas']['VocabularyRow'][];
      nextCursor: string | null;
    };
    VocabularyItem: {
      completed: boolean;
      lessonIds: components['schemas']['Id'][];
      level: components['schemas']['Level'];
      topicIds: components['schemas']['Id'][];
      word: components['schemas']['WordSummary'];
    };
    VocabularyItemInput: {
      lessonIds: components['schemas']['IdList'];
      level: components['schemas']['Level'];
      topicIds: components['schemas']['IdList'];
      wordId: components['schemas']['Id'];
    };
    VocabularyPage: {
      items: components['schemas']['VocabularyItem'][];
      nextCursor: string | null;
      pathId: components['schemas']['Id'];
      stats: components['schemas']['VocabularyStats'];
      versionNo: number;
    };
    VocabularyRow: {
      errors: string[];
      level: components['schemas']['Level'];
      partOfSpeech: string;
      rowId: components['schemas']['Id'];
      sourceLabel: string;
      stamp: components['schemas']['Stamp'];
      state: components['schemas']['RowState'];
      suggestedTopicIds: components['schemas']['Id'][];
      topicIds: components['schemas']['Id'][];
      wordId: components['schemas']['Id'] | null;
    };
    /** @description Unique wordId per level. Global total counts each word once and requires completion across all included levels. */
    VocabularyStats: {
      completedWordCount: number;
      levels: components['schemas']['LevelStats'][];
      wordCount: number;
    };
    Word: {
      affixes: components['schemas']['Affix'][];
      audioUkId: components['schemas']['Id'] | null;
      audioUsId: components['schemas']['Id'] | null;
      collocations: components['schemas']['Collocation'][];
      displayLevel: components['schemas']['Level'] | null;
      explanationVi: string | null;
      family: components['schemas']['FamilyGroup'][];
      forms: components['schemas']['WordForm'][];
      groups: components['schemas']['SenseGroup'][];
      headword: string;
      ipaUk: string | null;
      ipaUs: string | null;
      partsOfSpeech: string[];
      shortMeaningVi: string | null;
      wordId: components['schemas']['Id'];
    };
    WordCardInput: {
      wordId: components['schemas']['Id'];
    };
    WordForm: {
      form: string;
      label: string;
    };
    WordSummary: {
      displayLevel: components['schemas']['Level'] | null;
      headword: string;
      ipaUk: string | null;
      ipaUs: string | null;
      partsOfSpeech: string[];
      shortMeaningVi: string | null;
      wordId: components['schemas']['Id'];
    };
    WordSummaryPage: {
      items: components['schemas']['WordSummary'][];
      nextCursor: string | null;
    };
    XpEntry:
      | components['schemas']['CheckInEntry']
      | components['schemas']['LessonEntry']
      | components['schemas']['PerfectEntry']
      | components['schemas']['DailyPlanEntry']
      | components['schemas']['DueReviewEntry']
      | components['schemas']['ReversalEntry'];
    /** @description levelNo = 1 + floor(totalXp / 200). Entries scoped to selected date. Negative entries reverse exactly one original grant. */
    XpSummary: {
      entries: components['schemas']['XpEntry'][];
      label: string;
      levelNo: number;
      studyDate: components['schemas']['Date'];
      totalXp: number;
    };
  };
  responses: {
    /** @description request.invalid */
    Problem400: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem400'];
      };
    };
    /** @description session.expired auth.invalid_credentials */
    Problem401: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem401'];
      };
    };
    /** @description platform.forbidden account.email_unverified learner.onboarding_required account.suspended csrf.invalid */
    Problem403: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem403'];
      };
    };
    /** @description content.not_found */
    Problem404: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem404'];
      };
    };
    /** @description resource.changed request.key_conflict day.changed learning.device_in_use learning.transfer_expired account.already_exists auth.link_expired auth.handle_taken deck.last_card_confirmation_required planning.task_replaced class.enrollment_changed learning.active_attempt resource.invalid_state */
    Problem409: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem409'];
      };
    };
    /** @description resource.changed */
    Problem412: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem412'];
      };
    };
    /** @description media.too_large */
    Problem413: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem413'];
      };
    };
    /** @description media.unsupported */
    Problem415: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem415'];
      };
    };
    /** @description media.invalid_range */
    Problem416: {
      headers: {
        /** @description bytes *\/size */
        'Content-Range': string;
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem416'];
      };
    };
    /** @description learning.invalid_mode planning.invalid_task planning.no_matching_path planning.invalid_minutes class.invalid_join_code class.leave_confirmation_required ranking.invalid_period identity.immutable_identifier studio.invalid_asset learning.incomplete validation.failed auth.invalid_token */
    Problem422: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem422'];
      };
    };
    /** @description rate.limited */
    Problem429: {
      headers: {
        /** @description Wait this many seconds. */
        'Retry-After': number;
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem429'];
      };
    };
    /** @description server.unavailable */
    Problem500: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem500'];
      };
    };
    /** @description server.unavailable */
    Problem503: {
      headers: {
        [name: string]: unknown;
      };
      content: {
        'application/problem+json': components['schemas']['Problem503'];
      };
    };
  };
  parameters: {
    /** @description A01 token bound to current browser session. Refresh on identity change. */
    Csrf: string;
    /** @description Opaque token for this filter and order. Omit on first page. */
    Cursor: string;
    /** @description Strong quoted ETag built from the last stamp, e.g. "AQID". */
    IfMatch: string;
    /** @description One UUID per business intent. Reuse unchanged after transport failure. */
    Key: string;
    Limit: components['schemas']['Limit'];
  };
  requestBodies: never;
  headers: never;
  pathItems: never;
}
export type $defs = Record<string, never>;
export interface operations {
  listAccounts: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        q?: string;
        role?: components['schemas']['Role'];
        state?: components['schemas']['AccountState'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AccountPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  setAdminGroups: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        userId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['GroupAssignment'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Account'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  changeAccountState: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        userId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['AccountStateInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Account'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  blockAsset: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        assetId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Reason'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Asset'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listAuditEntries: {
    parameters: {
      query?: {
        action?: string;
        actorId?: components['schemas']['UserId'];
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        from?: components['schemas']['Date'];
        limit?: components['parameters']['Limit'];
        to?: components['schemas']['Date'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AuditEntryPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listClassReviews: {
    parameters: {
      query?: {
        classId?: components['schemas']['Id'];
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        state?: components['schemas']['ReviewState'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ReviewRoundPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  decideClassReview: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
        reviewId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['ClassDecision'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ReviewRound'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  setClassVisibility: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['ClassVisibility'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ManagedClass'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getAdminDashboard: {
    parameters: {
      query?: {
        from?: components['schemas']['Date'];
        to?: components['schemas']['Date'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AdminDashboard'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  blockVersion: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        lessonId: components['schemas']['Id'];
        versionId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['StampedReason'];
      };
    };
    responses: {
      /** @description No content */
      204: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  setLessonVisibility: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        lessonId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['LessonVisibility'];
      };
    };
    responses: {
      /** @description No content */
      204: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createPathVersion: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['PathInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PathVersion'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  publishPath: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        pathId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['PublishPathInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PathVersion'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createPermissionGroup: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['GroupPermissions'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PermissionGroup'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  updatePermissionGroup: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        groupId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['GroupUpdate'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PermissionGroup'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getPermissions: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PermissionCatalog'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getPlanningSettings: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PlanningSettings'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  setPlanningSettings: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['PlanningSettingsInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PlanningSettings'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listTeacherApplications: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        state?: components['schemas']['ApplicationState'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ApplicationPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createTeacher: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['TeacherInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Account'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  decideTeacher: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        userId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['TeacherDecision'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Application'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createTopic: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['TopicInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Topic'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  moveTopic: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        topicId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['TopicMove'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Topic'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  importVocabulary: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'multipart/form-data': components['schemas']['ImportInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['VocabularyImport'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      413: components['responses']['Problem413'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getVocabularyImport: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        state?: components['schemas']['RowState'];
      };
      header?: never;
      path: {
        importId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['VocabularyImportPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  decideVocabularyRow: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        importId: components['schemas']['Id'];
        rowId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['RowDecision'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['VocabularyRow'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  reverseXp: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        grantId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Reason'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ReversalEntry'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  startAttempt: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['StartInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AttemptReceipt'];
        };
      };
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AttemptReceipt'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getAttempt: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        attemptId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AttemptView'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  actOnAttempt: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        attemptId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['ActionInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AttemptReceipt'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getAttemptAsset: {
    parameters: {
      query?: never;
      header?: {
        /** @description Single byte range, e.g. bytes=0-1023 */
        Range?: string;
      };
      path: {
        assetId: components['schemas']['Id'];
        attemptId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          /** @description Byte serving enabled */
          'Accept-Ranges': 'bytes';
          [name: string]: unknown;
        };
        content: {
          'audio/*': string;
          'image/*': string;
          'video/*': string;
        };
      };
      /** @description Partial content */
      206: {
        headers: {
          /** @description Byte serving enabled */
          'Accept-Ranges': 'bytes';
          /** @description bytes first-last/size */
          'Content-Range': string;
          [name: string]: unknown;
        };
        content: {
          'audio/*': string;
          'image/*': string;
          'video/*': string;
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      416: components['responses']['Problem416'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  confirmEmail: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Token'];
      };
    };
    responses: {
      /** @description No content */
      204: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getCsrfToken: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          /** @description Session, antiforgery or transaction cookie as defined by the auth flow. Never read from JS. */
          'Set-Cookie'?: string;
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Token'];
        };
      };
      400: components['responses']['Problem400'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  forgotPassword: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['EmailInput'];
      };
    };
    responses: {
      /** @description Accepted */
      202: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  finishGoogleSignIn: {
    parameters: {
      query: {
        code?: string;
        error?: string;
        state: string;
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Browser redirect */
      302: {
        headers: {
          /** @description /auth/complete, /auth/google/register, /auth/google/verify-account or /auth/error */
          Location: string;
          /** @description Session, antiforgery or transaction cookie as defined by the auth flow. Never read from JS. */
          'Set-Cookie'?: string;
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  linkGoogle: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Empty'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          /** @description Session, antiforgery or transaction cookie as defined by the auth flow. Never read from JS. */
          'Set-Cookie'?: string;
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Session'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  registerGoogle: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['GoogleRegistration'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          /** @description Session, antiforgery or transaction cookie as defined by the auth flow. Never read from JS. */
          'Set-Cookie'?: string;
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Registration'];
        };
      };
      400: components['responses']['Problem400'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  startGoogleSignIn: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Browser redirect */
      302: {
        headers: {
          /** @description Google authorization URL */
          Location: string;
          /** @description Session, antiforgery or transaction cookie as defined by the auth flow. Never read from JS. */
          'Set-Cookie'?: string;
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  login: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['LoginInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          /** @description Session, antiforgery or transaction cookie as defined by the auth flow. Never read from JS. */
          'Set-Cookie'?: string;
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Session'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  logout: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Empty'];
      };
    };
    responses: {
      /** @description No content */
      204: {
        headers: {
          /** @description Session, antiforgery or transaction cookie as defined by the auth flow. Never read from JS. */
          'Set-Cookie'?: string;
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  register: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['RegisterInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Registration'];
        };
      };
      400: components['responses']['Problem400'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  resendConfirmation: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['EmailInput'];
      };
    };
    responses: {
      /** @description Accepted */
      202: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  resetPassword: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['ResetInput'];
      };
    };
    responses: {
      /** @description No content */
      204: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listClasses: {
    parameters: {
      query?: {
        cefr?: components['schemas']['Level'];
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        q?: string;
        teacherId?: components['schemas']['UserId'];
        topicId?: components['schemas']['Id'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ClassCardPage'];
        };
      };
      400: components['responses']['Problem400'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getClass: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ClassDetail'];
        };
      };
      400: components['responses']['Problem400'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  enroll: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['EnrollInput'];
      };
    };
    responses: {
      /** @description Active */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ActiveEnrollment'];
        };
      };
      /** @description Pending */
      202: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PendingEnrollment'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  leaveClass: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['LeaveInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Enrollment'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listComments: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
      };
      header?: never;
      path: {
        classId: components['schemas']['Id'];
        lessonId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['CommentPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  postComment: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
        lessonId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['AddComment'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Comment'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  deleteComment: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description Strong quoted ETag built from the last stamp, e.g. "AQID". */
        'If-Match': components['parameters']['IfMatch'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
        commentId: components['schemas']['Id'];
        lessonId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description No content */
      204: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      412: components['responses']['Problem412'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  editComment: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
        commentId: components['schemas']['Id'];
        lessonId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['EditComment'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Comment'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  hideComment: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
        commentId: components['schemas']['Id'];
        lessonId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['StampedReason'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Comment'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getClassProgress: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ClassProgress'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  searchDictionary: {
    parameters: {
      query: {
        cefr?: components['schemas']['Level'];
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        direction?: 'EnVi' | 'ViEn';
        limit?: components['parameters']['Limit'];
        partOfSpeech?: string;
        q: string;
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['WordSummaryPage'];
        };
      };
      400: components['responses']['Problem400'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listAffixes: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        kind?: components['schemas']['AffixKind'];
        limit?: components['parameters']['Limit'];
        q?: string;
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AffixPage'];
        };
      };
      400: components['responses']['Problem400'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getAffixWords: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        q?: string;
      };
      header?: never;
      path: {
        affixId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['WordSummaryPage'];
        };
      };
      400: components['responses']['Problem400'];
      404: components['responses']['Problem404'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getDictionaryAudio: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        assetId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'audio/*': string;
        };
      };
      400: components['responses']['Problem400'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listIrregularVerbs: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        q?: string;
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['IrregularVerbPage'];
        };
      };
      400: components['responses']['Problem400'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getWord: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        wordId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Word'];
        };
      };
      400: components['responses']['Problem400'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getLeaderboard: {
    parameters: {
      query: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        period: components['schemas']['Period'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Ranking'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listLessons: {
    parameters: {
      query?: {
        cefr?: components['schemas']['Level'];
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        difficulty?: components['schemas']['Difficulty'];
        limit?: components['parameters']['Limit'];
        mode?: components['schemas']['Mode'];
        module?: components['schemas']['Module'];
        q?: string;
        topicId?: components['schemas']['Id'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['LessonCardPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getSession: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Session'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  patchProfile: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['ProfilePatch'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Session'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listCards: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        deckId?: components['schemas']['Id'];
        dueOnly?: boolean;
        limit?: components['parameters']['Limit'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['CardPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  pauseCard: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        cardId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['PauseCardInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Card'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  reviewCard: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        cardId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['CardReviewInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ReviewReceipt'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  checkIn: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['CheckInInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['DayReceipt'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listConversations: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ConversationPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listMessages: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
      };
      header?: never;
      path: {
        otherId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['MessagePage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  sendMessage: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        otherId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['MessageInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Message'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getDay: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Day'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listDecks: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['DeckPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createDeck: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['DeckInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Deck'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  saveCard: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        deckId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['CardInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Card'];
        };
      };
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Card'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  removeCard: {
    parameters: {
      query?: {
        confirmLastCard?: boolean;
      };
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description Strong quoted ETag built from the last stamp, e.g. "AQID". */
        'If-Match': components['parameters']['IfMatch'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        cardId: components['schemas']['Id'];
        deckId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description No content */
      204: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      412: components['responses']['Problem412'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listEnrollments: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        state?: components['schemas']['EnrollmentState'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['EnrollmentPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  subscribeEvents: {
    parameters: {
      query?: never;
      header?: {
        /** @description Last delivered event, exclusive. */
        'Last-Event-ID'?: components['schemas']['Id'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          /**
           * @example id: 3012
           *     event: MessageCreated
           *     data: {"eventId":"3012","kind":"MessageCreated","occurredAt":"2026-12-18T05:00:00Z","otherId":"14a857ce-e204-41fe-b155-5e414418c411","message":{"messageId":"901","senderId":"14a857ce-e204-41fe-b155-5e414418c411","clientId":"f9c06d8c-64cc-4814-ae96-934ddd2fb20b","body":"Tối nay cùng ôn từ nhé 👋","sentAt":"2026-12-18T05:00:00Z"},"notification":null}
           */
          'text/event-stream': string;
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listFriendships: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        direction?: components['schemas']['FriendDirection'];
        limit?: components['parameters']['Limit'];
        state?: components['schemas']['Relationship'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['FriendshipPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  changeFriendship: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        otherId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['FriendshipInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Friendship'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  requestFriendship: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        otherId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Empty'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Friendship'];
        };
      };
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Friendship'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listLessonProgress: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        lessonId?: components['schemas']['Id'];
        limit?: components['parameters']['Limit'];
        module?: components['schemas']['Module'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['LessonProgressPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listNotifications: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        unreadOnly?: boolean;
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['NotificationPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  readNotification: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        notificationId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Empty'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Notification'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getPlanningOptions: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PlanningOptions'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createPlan: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['PlanInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Plan'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  finishPlan: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        planId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Stamped'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Plan'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getPreferences: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PreferenceResult'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  patchPreferences: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['PreferencesPatch'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Preferences'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  claimStudyDevice: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Empty'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['StudyDevice'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  releaseStudyDevice: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['ReleaseInput'];
      };
    };
    responses: {
      /** @description No content */
      204: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  transferStudyDevice: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['TransferInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['StudyDevice'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listTasks: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        filter?: components['schemas']['TaskFilter'];
        from?: components['schemas']['Date'];
        limit?: components['parameters']['Limit'];
        planId?: components['schemas']['Id'];
        to?: components['schemas']['Date'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['TaskPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getTeacherApplication: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ApplicationResult'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  submitTeacherApplication: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['TeacherApplicationInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Application'];
        };
      };
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Application'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getXp: {
    parameters: {
      query?: {
        date?: components['schemas']['Date'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['XpSummary'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listPaths: {
    parameters: {
      query?: {
        accent?: components['schemas']['Accent'];
        cefr?: components['schemas']['Level'];
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        kind?: components['schemas']['PathKind'];
        limit?: components['parameters']['Limit'];
        module?: components['schemas']['Module'];
        q?: string;
        topicId?: components['schemas']['Id'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PathPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getPath: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        pathId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PathDetail'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getVocabularyProgress: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        level?: components['schemas']['Level'];
        limit?: components['parameters']['Limit'];
        topicId?: components['schemas']['Id'];
      };
      header?: never;
      path: {
        pathId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['VocabularyPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  findPerson: {
    parameters: {
      query: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        q: string;
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['PublicPersonPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listSounds: {
    parameters: {
      query: {
        accent: components['schemas']['Accent'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['SoundList'];
        };
      };
      400: components['responses']['Problem400'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  uploadAsset: {
    parameters: {
      query?: never;
      header: {
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'multipart/form-data': components['schemas']['FileUpload'];
      };
    };
    responses: {
      /** @description Accepted */
      202: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Asset'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      413: components['responses']['Problem413'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getAssetStatus: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        assetId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Asset'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listStudioLessons: {
    parameters: {
      query?: {
        classId?: components['schemas']['Id'];
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        module?: components['schemas']['Module'];
        q?: string;
        visibility?: components['schemas']['Visibility'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['LessonPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createLesson: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['LessonInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Lesson'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createDraft: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        lessonId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['DraftInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Version'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  previewDraft: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        lessonId: components['schemas']['Id'];
        versionId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['AuthorPreview'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  replaceDraft: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        lessonId: components['schemas']['Id'];
        versionId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['DraftUpdate'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Version'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  publishLesson: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        lessonId: components['schemas']['Id'];
        versionId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Stamped'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Version'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getCredentialImage: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        assetId: components['schemas']['Id'];
        userId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'image/*': string;
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listManagedClasses: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        q?: string;
        state?: components['schemas']['ClassState'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ManagedClassPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  createClass: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['ClassInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ManagedClass'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  patchClass: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['ClassPatch'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ManagedClass'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listEnrollmentRequests: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
      };
      header?: never;
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['JoinRequestPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  setClassGate: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['GateInput'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ManagedClass'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  issueClassCode: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Stamped'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['JoinCode'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listClassLearners: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        q?: string;
      };
      header?: never;
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['RosterMemberPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  decideEnrollment: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
        learnerId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['EnrollmentDecision'];
      };
    };
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Enrollment'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  addSection: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['SectionInput'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['Section'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  submitClass: {
    parameters: {
      query?: never;
      header: {
        /** @description One UUID per business intent. Reuse unchanged after transport failure. */
        'Idempotency-Key': components['parameters']['Key'];
        /** @description A01 token bound to current browser session. Refresh on identity change. */
        'X-CSRF-TOKEN': components['parameters']['Csrf'];
      };
      path: {
        classId: components['schemas']['Id'];
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': components['schemas']['Stamped'];
      };
    };
    responses: {
      /** @description Created */
      201: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['ReviewRound'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      404: components['responses']['Problem404'];
      409: components['responses']['Problem409'];
      415: components['responses']['Problem415'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getTeacherDashboard: {
    parameters: {
      query?: {
        classId?: components['schemas']['Id'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['TeacherDashboard'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listTeachers: {
    parameters: {
      query?: {
        cefr?: components['schemas']['Level'];
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        q?: string;
        topicId?: components['schemas']['Id'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['TeacherCardPage'];
        };
      };
      400: components['responses']['Problem400'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  getTeacher: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        teacherId: components['schemas']['UserId'];
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['TeacherCard'];
        };
      };
      400: components['responses']['Problem400'];
      404: components['responses']['Problem404'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
  listTopics: {
    parameters: {
      query?: {
        /** @description Opaque token for this filter and order. Omit on first page. */
        cursor?: components['parameters']['Cursor'];
        limit?: components['parameters']['Limit'];
        module?: components['schemas']['Module'];
        parentId?: components['schemas']['Id'];
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description OK */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': components['schemas']['TopicPage'];
        };
      };
      400: components['responses']['Problem400'];
      401: components['responses']['Problem401'];
      403: components['responses']['Problem403'];
      422: components['responses']['Problem422'];
      429: components['responses']['Problem429'];
      500: components['responses']['Problem500'];
      503: components['responses']['Problem503'];
    };
  };
}
