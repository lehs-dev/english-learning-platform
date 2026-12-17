# EStudy trong trình duyệt

## Ranh giới

Tại 12d79ddf, main.jsx khởi động App.jsx. useSession, useRemote, CourseHub và các workspace cũ phụ thuộc dữ liệu v1. Giữ chế độ demo v1 tách biệt ở điểm ghép App. Dùng lại LandingPage, Trial cục bộ, Brand, điều hướng hash, các thành phần giao diện và CSS nền giấy. Phiên v2 do getSession quyết định. Không chuyển đổi tài khoản demo thành phiên cookie.

## Bản đồ màn hình và hợp đồng

Đây là phạm vi tích hợp, không phải kết quả kiểm thử. Mã ngắn tương ứng với x-id trong OpenAPI.

### Phiên, đăng ký, đăng nhập và hồ sơ

A01 `getCsrfToken` · A02 `register` · A03 `login` · A04 `getSession` · A09 `patchProfile` · A05 `logout` · A06 `confirmEmail` · A07 `forgotPassword` · A08 `resetPassword` · A10 `getPreferences` · A11 `patchPreferences` · A12 `startGoogleSignIn` · A13 `finishGoogleSignIn` · A14 `resendConfirmation` · A15 `linkGoogle` · A16 `registerGoogle`

### Lịch, thiết lập, kho bài và xếp hạng

P01 `listTopics` · P02 `listPaths` · P03 `getPath` · P04 `listLessons` · P05 `getDay` · P06 `checkIn` · P07 `createPlan` · P08 `listTasks` · P09 `finishPlan` · P10 `getXp` · P11 `getLeaderboard` · P12 `getPlanningOptions`

### Học và tiến độ

L01 `startAttempt` · L02 `getAttempt` · L03 `actOnAttempt` · L04 `getAttemptAsset` · L05 `listLessonProgress` · L06 `claimStudyDevice` · L07 `transferStudyDevice` · L08 `releaseStudyDevice`

### Danh mục, lớp và thảo luận

C01 `listTeachers` · C02 `getTeacher` · C03 `listClasses` · C04 `getClass` · C05 `enroll` · C06 `listEnrollments` · C07 `leaveClass` · C08 `getClassProgress` · C09 `listComments` · C10 `postComment` · C11 `hideComment` · C12 `editComment` · C13 `deleteComment`

### Tra từ, Oxford và ôn thẻ

V01 `searchDictionary` · V02 `listIrregularVerbs` · V03 `listAffixes` · V04 `getAffixWords` · V05 `listSounds` · V06 `getDictionaryAudio` · V07 `listDecks` · V08 `createDeck` · V09 `listCards` · V10 `saveCard` · V11 `removeCard` · V12 `reviewCard` · V13 `pauseCard` · V14 `getWord` · V15 `getVocabularyProgress`

### Hồ sơ giảng viên, lớp và biên soạn

T01 `getTeacherApplication` · T02 `submitTeacherApplication` · T03 `listManagedClasses` · T04 `createClass` · T05 `patchClass` · T06 `submitClass` · T07 `setClassGate` · T08 `addSection` · T09 `listClassLearners` · T10 `decideEnrollment` · T11 `createLesson` · T19 `listStudioLessons` · T12 `createDraft` · T13 `replaceDraft` · T14 `previewDraft` · T15 `publishLesson` · T16 `uploadAsset` · T17 `getAssetStatus` · T18 `getTeacherDashboard` · T20 `listEnrollmentRequests` · T21 `issueClassCode` · T22 `getCredentialImage`

### Quản trị và phát hành

M01 `listTeacherApplications` · M02 `decideTeacher` · M03 `listClassReviews` · M04 `decideClassReview` · M05 `setClassVisibility` · M06 `setLessonVisibility` · M07 `blockVersion` · M08 `createPathVersion` · M09 `publishPath` · M10 `listAccounts` · M11 `changeAccountState` · M12 `getPermissions` · M13 `listAuditEntries` · M14 `reverseXp` · M15 `getAdminDashboard` · M16 `createTopic` · M17 `moveTopic` · M18 `blockAsset` · M19 `createTeacher` · M20 `createPermissionGroup` · M21 `updatePermissionGroup` · M22 `setAdminGroups` · M25 `getPlanningSettings` · M26 `setPlanningSettings` · M27 `importVocabulary` · M28 `getVocabularyImport` · M29 `decideVocabularyRow`

### Bạn bè, chat và thông báo

S01 `findPerson` · S02 `listFriendships` · S03 `requestFriendship` · S04 `changeFriendship` · S05 `listConversations` · S06 `listMessages` · S07 `sendMessage` · S09 `listNotifications` · S10 `readNotification` · S11 `subscribeEvents`
