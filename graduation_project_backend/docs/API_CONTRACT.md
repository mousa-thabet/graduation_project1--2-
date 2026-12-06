# AreaTk Backend API Contract

> Generated strictly from the implemented Controllers, DTOs, Services, and configuration in `graduation_project_backend`.

---

## 1. Base URLs, CORS & Frontend Connection

### Local Development Profiles (`Properties/launchSettings.json`)
- **`https` profile:** `https://localhost:7110;http://localhost:5190`
- **`http` profile:** `http://localhost:5190`

Recommended `.env.local` for React/Vite (`graduation_project_frontend/graduation_project1`, which runs on `http://localhost:5173` via `vite`):
- When launching Backend with the `https` profile:
  ```env
  VITE_API_BASE_URL=https://localhost:7110
  ```
- When launching Backend with the `http` profile:
  ```env
  VITE_API_BASE_URL=http://localhost:5190
  ```

> Never store JWT signing keys, connection strings, or server secrets in Frontend files or `VITE_*` variables.

### CORS (`Program.cs` + `appsettings.Development.json`)
- Development allowed origins (`Cors:AllowedOrigins`):
  - `http://localhost:5173`, `https://localhost:5173`
  - `http://127.0.0.1:5173`, `https://127.0.0.1:5173`
  - `http://localhost:4173`, `http://127.0.0.1:4173`
- Policy allows explicit origins (`WithOrigins`) with `AllowAnyHeader()` and `AllowAnyMethod()` (no `AllowAnyOrigin`, no cookie credentials).
- Production (`appsettings.json`) leaves `Cors:AllowedOrigins` empty unless explicitly configured per deployment.

---

## 2. Authentication, Serialization & Common Conventions

### JWT Bearer Header
Send the JWT returned by `POST /api/auth/register` or `POST /api/auth/login` on authenticated requests (and optionally on `[AllowAnonymous]` endpoints where user context filters blocks/memberships/votes):
```http
Authorization: Bearer <token>
```
- **Default token lifetime:** `15` minutes (`Jwt:AccessTokenMinutes` in `appsettings.json`). No refresh-token endpoint exists yet.
- **Claims issued:** `sub`, `nameidentifier` (`Guid`), `name` (`UserName`), `jti`, optional `email`, and `role` (`"Student"`, `"Admin"`).
- **Live user check:** `JwtBearerEvents.OnTokenValidated` verifies on every authenticated request that the user exists and has `IsActive == true && IsDeleted == false`.

### JSON, Timestamps & Pagination
- **JSON casing:** `camelCase` (`System.Text.Json`, `JsonNamingPolicy.CamelCase`).
- **Timestamps:** All `DateTime` fields represent UTC ISO 8601 strings (`*Utc`), **except** `AuthResponse.expiresAt`, which is Unix epoch milliseconds (`long`).
- **Standard `PagedResponse<T>` shape:**
  ```json
  {
    "items": [],
    "page": 1,
    "pageSize": 20,
    "totalCount": 0,
    "totalPages": 0,
    "hasNextPage": false,
    "hasPreviousPage": false
  }
  ```
  - `page >= 1`, `pageSize >= 1`, server max clamp `MaxPageSize = 50`.

### Error Shapes & Known Consistency Notes
1. **Automatic ASP.NET Core ModelState (`400 BadRequest`):** Returns RFC 9110 `ValidationProblemDetails` (`{ "title": "...", "status": 400, "errors": { "Field": ["..."] } }`).
2. **Service validation in `POST /api/auth/register` (`400 BadRequest`):** Returns `{ "errors": ["..."] }`.
3. **All other domain/controller errors (`400`, `403`, `404`, `409`, `503`):** Return `{ "message": "..." }`.
4. **`401 Unauthorized`:** JWT challenge and some controller checks (`MediaController`, `NotificationsController`, `StudyRoomsController`) return empty body; other controllers return `{ "message": "The authenticated user could not be resolved." }`.
5. **User DTO naming difference:** `UserResponse` (used in `AuthResponse` and `GET /api/auth/me`) uses `id` (`string`) and `username` (lowercase `n`), while profile/content/search DTOs use `userId` (`Guid`) and `userName` (camelCase `N`).

### Rate Limiting
- `"auth"` fixed-window limiter (`10` requests per `1 minute` per client IP) is applied to all routes in `AuthController` (`429 TooManyRequests` when exceeded).

---

## 3. Auth (`/api/auth`)

| Method | Route | Auth | Request DTO | Response DTO | Codes |
|---|---|---|---|---|---|
| `POST` | `/api/auth/register` | AllowAnonymous | `RegisterRequest` | `AuthResponse` | `201`, `400`, `429` |
| `POST` | `/api/auth/login` | AllowAnonymous | `LoginRequest` | `AuthResponse` | `200`, `400`, `401`, `429` |
| `GET` | `/api/auth/me` | Authorize | — | `UserResponse` | `200`, `401`, `429` |
| `POST` | `/api/auth/forgot-password` | AllowAnonymous | `ForgotPasswordRequest` | `{ message }` | `200`, `400`, `429`, `503` |
| `POST` | `/api/auth/reset-password` | AllowAnonymous | `ResetPasswordRequest` | `{ message }` | `200`, `400`, `429` |

**Example `POST /api/auth/register` (`RegisterRequest`):**
```json
{
  "username": "ahmed_dev",
  "email": "ahmed@example.com",
  "password": "Password123",
  "confirmPassword": "Password123",
  "terms": true
}
```
- Rules: `username` min length 3 (`^[A-Za-z0-9_.]+$`), valid `email`, `password` min length 8 (requires digit + uppercase), `terms == true`.

**Example `POST /api/auth/login` (`LoginRequest`) & `AuthResponse` (`200 OK`):**
```json
{
  "account": "ahmed_dev",
  "password": "Password123"
}
```
```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": 1796587800000,
  "user": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "username": "ahmed_dev",
    "email": "ahmed@example.com",
    "roles": ["Student"]
  }
}
```

> Note: `POST /api/auth/forgot-password` currently returns `503 ServiceUnavailable` because `UnavailableEmailSender` is registered.

---

## 4. Users, Profiles, Block & Follow (`/api/users`)

| Method | Route | Auth | Query / Request | Response DTO | Codes |
|---|---|---|---|---|---|
| `GET` | `/api/users/{userId}` | AllowAnonymous | — | `PublicUserProfileResponse` | `200`, `400`, `404` |
| `GET` | `/api/users/me/profile` | Authorize | — | `MyProfileResponse` | `200`, `401`, `404` |
| `PUT` | `/api/users/me/profile` | Authorize | `UpdateMyProfileRequest` | `MyProfileResponse` | `200`, `400`, `401`, `403`, `404` |
| `GET` | `/api/users/me/study-profile` | Authorize | — | `StudyProfileResponse` | `200`, `401`, `404` |
| `PUT` | `/api/users/me/study-profile` | Authorize | `UpdateStudyProfileRequest` | `StudyProfileResponse` | `200`, `400`, `401`, `403`, `404` |
| `GET` | `/api/users/me/community-profile` | Authorize | — | `CommunityProfileResponse` | `200`, `401`, `404` |
| `PUT` | `/api/users/me/community-profile` | Authorize | `UpdateCommunityProfileRequest` | `CommunityProfileResponse` | `200`, `400`, `401`, `403`, `404` |
| `GET` | `/api/users/blocked` | Authorize | — | `BlockedUserResponse[]` | `200`, `401` |
| `POST` | `/api/users/{userId}/block` | Authorize | — | `BlockedUserResponse` | `201`, `400`, `401`, `404`, `409` |
| `DELETE` | `/api/users/{userId}/block` | Authorize | — | — | `204`, `400`, `401`, `404` |
| `POST` | `/api/users/{userId}/follow` | Authorize | — | `FollowUserResponse` | `200`, `201`, `400`, `401`, `404` |
| `DELETE` | `/api/users/{userId}/follow` | Authorize | — | — | `204`, `400`, `401`, `404` |
| `GET` | `/api/users/{userId}/followers` | AllowAnonymous | `page=1`, `pageSize=20` | `PagedResponse<FollowUserResponse>` | `200`, `400`, `404` |
| `GET` | `/api/users/{userId}/following` | AllowAnonymous | `page=1`, `pageSize=20` | `PagedResponse<FollowUserResponse>` | `200`, `400`, `404` |
| `GET` | `/api/users/me/following` | Authorize | `page=1`, `pageSize=20` | `PagedResponse<FollowUserResponse>` | `200`, `400`, `401` |
| `GET` | `/api/users/{userId}/follow-status` | AllowAnonymous | — | `FollowStatusResponse` | `200`, `400`, `404` |

**Example `PublicUserProfileResponse` (`GET /api/users/{userId}`):**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userName": "ahmed_dev",
  "displayName": "Ahmed",
  "avatarMediaId": "11111111-1111-1111-1111-111111111111",
  "avatarUrl": "/api/media/11111111-1111-1111-1111-111111111111/content",
  "createdAtUtc": "2026-12-06T12:00:00Z",
  "studyProfile": {
    "bio": "CS student",
    "university": "Cairo University",
    "location": "Cairo",
    "website": "https://example.com",
    "joinedAtUtc": "2026-12-06T12:00:00Z",
    "coverMediaId": null,
    "coverUrl": null,
    "pinnedPostId": null
  },
  "communityProfile": {
    "headline": "Backend Developer",
    "bio": "Building APIs",
    "university": "Cairo University",
    "website": "",
    "joinedAtUtc": "2026-12-06T12:00:00Z",
    "coverMediaId": null,
    "coverUrl": null,
    "pinnedPostId": null
  }
}
```

**Example `UpdateMyProfileRequest` (`PUT /api/users/me/profile`):**
```json
{
  "displayName": "Ahmed Ali",
  "avatarMediaId": "11111111-1111-1111-1111-111111111111"
}
```
- `avatarMediaId` must belong to the current user, be non-deleted, and have `purpose == "Avatar"`.
- `coverMediaId` in `UpdateStudyProfileRequest` / `UpdateCommunityProfileRequest` must belong to the current user, be non-deleted, and have `purpose == "ProfileCover"`.

**Example `FollowStatusResponse` (`GET /api/users/{userId}/follow-status`):**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "isFollowing": true,
  "isFollowedBy": false,
  "followersCount": 12,
  "followingCount": 8
}
```

---

## 5. Communities, Branches & Memberships (`/api/communities`, `/api/branches`)

| Method | Route | Auth | Query | Response DTO | Codes |
|---|---|---|---|---|---|
| `GET` | `/api/communities` | AllowAnonymous | — | `CommunityResponse[]` | `200` |
| `GET` | `/api/communities/my-memberships` | Authorize | — | `MyCommunityMembershipResponse[]` | `200`, `401` |
| `GET` | `/api/communities/{communityId}` | AllowAnonymous | — | `CommunityDetailResponse` | `200`, `400`, `404` |
| `GET` | `/api/communities/{communityId}/branches` | AllowAnonymous | — | `BranchResponse[]` | `200`, `400`, `404` |
| `GET` | `/api/communities/{communityId}/branches/{branchId}` | AllowAnonymous | — | `BranchResponse` | `200`, `400`, `404` |
| `POST` | `/api/communities/{communityId}/join` | Authorize | — | `CommunityMembershipResponse` | `201`, `400`, `401`, `404`, `409` |
| `DELETE` | `/api/communities/{communityId}/leave` | Authorize | — | — | `204`, `400`, `401`, `404` |
| `GET` | `/api/communities/{communityId}/members` | AllowAnonymous | `page=1`, `pageSize=20` | `PagedResponse<MembershipMemberResponse>` | `200`, `400`, `404` |
| `GET` | `/api/branches/my-memberships` | Authorize | `communityId?` | `MyBranchMembershipResponse[]` | `200`, `400`, `401` |
| `GET` | `/api/branches/{branchId}` | AllowAnonymous | — | `BranchResponse` | `200`, `400`, `404` |
| `POST` | `/api/branches/{branchId}/join` | Authorize | — | `BranchMembershipResponse` | `201`, `400`, `401`, `404`, `409` |
| `DELETE` | `/api/branches/{branchId}/leave` | Authorize | — | — | `204`, `400`, `401`, `404` |
| `GET` | `/api/branches/{branchId}/members` | AllowAnonymous | `page=1`, `pageSize=20` | `PagedResponse<MembershipMemberResponse>` | `200`, `400`, `404` |

**Example `CommunityResponse`:**
```json
{
  "id": "22222222-2222-2222-2222-222222222222",
  "nameAr": "علوم الحاسوب",
  "nameEn": "Computer Science",
  "descriptionAr": "مسار علوم الحاسوب",
  "descriptionEn": "Computer Science track",
  "color": "#2563eb",
  "isGeneral": false,
  "branchCount": 4,
  "memberCount": 120,
  "createdAtUtc": "2026-12-04T13:38:26Z",
  "updatedAtUtc": null
}
```

---

## 6. Courses & Lessons (`/api/courses`, `/api/lessons`)

| Method | Route | Auth | Query | Response DTO | Codes |
|---|---|---|---|---|---|
| `GET` | `/api/courses` | AllowAnonymous | `communityId?`, `branchId?`, `level?` (`Beginner`/`Intermediate`/`Advanced`), `search?` | `CourseResponse[]` | `200`, `400` |
| `GET` | `/api/courses/my-enrollments` | Authorize | — | `MyCourseEnrollmentResponse[]` | `200`, `401` |
| `GET` | `/api/courses/{courseId}` | AllowAnonymous | — | `CourseDetailResponse` | `200`, `400`, `404` |
| `GET` | `/api/courses/{courseId}/lessons` | AllowAnonymous | — | `CourseLessonResponse[]` | `200`, `400`, `404` |
| `POST` | `/api/courses/{courseId}/enroll` | Authorize | — | `CourseEnrollmentResponse` | `201`, `400`, `401`, `404`, `409` |
| `GET` | `/api/courses/{courseId}/progress` | Authorize | — | `CourseProgressResponse` | `200`, `400`, `401`, `404` |
| `GET` | `/api/lessons/{lessonId}` | AllowAnonymous | — | `CourseLessonResponse` | `200`, `400`, `404` |
| `POST` | `/api/lessons/{lessonId}/progress` | Authorize | — | `LessonProgressResponse` | `200`, `201`, `400`, `401`, `403`, `404` |

**Example `CourseResponse`:**
```json
{
  "id": "33333333-3333-3333-3333-333333333333",
  "authorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "authorDisplayName": "Dr. Omar",
  "authorUserName": "omar_codes",
  "communityId": "22222222-2222-2222-2222-222222222222",
  "communityNameAr": "علوم الحاسوب",
  "communityNameEn": "Computer Science",
  "branchId": null,
  "branchNameAr": null,
  "branchNameEn": null,
  "level": "Beginner",
  "title": "Algorithms 101",
  "description": "Foundations of algorithms",
  "status": "Published",
  "lessonCount": 10,
  "totalDurationMinutes": 180,
  "enrollmentCount": 42,
  "createdAtUtc": "2026-12-04T13:38:26Z",
  "updatedAtUtc": null,
  "publishedAtUtc": "2026-12-04T14:00:00Z"
}
```

---

## 7. Exams (`/api/exams`)

| Method | Route | Auth | Query / Request | Response DTO | Codes |
|---|---|---|---|---|---|
| `GET` | `/api/exams` | AllowAnonymous | `communityId?`, `branchId?`, `search?` | `ExamSummaryResponse[]` | `200`, `400` |
| `GET` | `/api/exams/{examId}` | AllowAnonymous | — | `ExamDetailResponse` | `200`, `400`, `404` |
| `POST` | `/api/exams/{examId}/start` | Authorize | — | `ExamAttemptDetailResponse` | `201`, `400`, `401`, `404` |
| `GET` | `/api/exams/attempts/my` | Authorize | — | `MyExamAttemptResponse[]` | `200`, `401` |
| `GET` | `/api/exams/attempts/{attemptId}` | Authorize | — | `ExamAttemptDetailResponse` | `200`, `400`, `401`, `403`, `404` |
| `POST` | `/api/exams/attempts/{attemptId}/submit` | Authorize | `SubmitExamAttemptRequest` | `ExamAttemptResultResponse` | `200`, `400`, `401`, `403`, `404`, `409` |
| `GET` | `/api/exams/attempts/{attemptId}/result` | Authorize | — | `ExamAttemptResultResponse` | `200`, `400`, `401`, `403`, `404`, `409` |

- `ExamQuestionResponse` omits `correctOptionId` and `explanation` before submission. `ExamQuestionResultResponse` includes them after submission.

**Example `SubmitExamAttemptRequest`:**
```json
{
  "answers": [
    {
      "questionId": "44444444-4444-4444-4444-444444444444",
      "selectedOptionId": "55555555-5555-5555-5555-555555555555"
    }
  ]
}
```

---

## 8. Posts, Comments, Social, Polls & Feed

### Personalized Feed (`/api/feed`)
| Method | Route | Auth | Query | Response DTO | Codes |
|---|---|---|---|---|---|
| `GET` | `/api/feed` | Authorize | `page=1`, `pageSize=20`, `section?` (`Study`/`Community`), `type?` (`Post`/`Question`/`Live`/`Video`), `includeOwn=true` | `PagedResponse<PostResponse>` | `200`, `400`, `401` |

### Posts & Post Social (`/api/posts`, `/api/communities/.../posts`)
| Method | Route | Auth | Query / Request | Response DTO | Codes |
|---|---|---|---|---|---|
| `GET` | `/api/posts` | AllowAnonymous | `page=1`, `pageSize=20`, `section?`, `type?`, `communityId?`, `branchId?`, `authorId?`, `tag?`, `search?` | `PagedResponse<PostResponse>` | `200`, `400` |
| `GET` | `/api/posts/{postId}` | AllowAnonymous | — | `PostResponse` | `200`, `400`, `404` |
| `GET` | `/api/communities/{communityId}/posts` | AllowAnonymous | `page=1`, `pageSize=20`, `branchId?`, `type?`, `search?` | `PagedResponse<PostResponse>` | `200`, `400`, `404` |
| `GET` | `/api/communities/{communityId}/branches/{branchId}/posts` | AllowAnonymous | `page=1`, `pageSize=20`, `type?`, `search?` | `PagedResponse<PostResponse>` | `200`, `400`, `404` |
| `POST` | `/api/posts` | Authorize | `CreatePostRequest` | `PostResponse` | `201`, `400`, `401`, `404` |
| `PUT` | `/api/posts/{postId}` | Authorize | `UpdatePostRequest` | `PostResponse` | `200`, `400`, `401`, `403`, `404` |
| `DELETE` | `/api/posts/{postId}` | Authorize | — | — | `204`, `400`, `401`, `403`, `404` |
| `GET` | `/api/posts/{postId}/comments` | AllowAnonymous | `page=1`, `pageSize=20`, `parentCommentId?` | `PagedResponse<CommentResponse>` | `200`, `400`, `404` |
| `POST` | `/api/posts/{postId}/comments` | Authorize | `CreateCommentRequest` | `CommentResponse` | `201`, `400`, `401`, `404` |
| `GET` | `/api/posts/saved` | Authorize | `page=1`, `pageSize=20` | `PagedResponse<SavedPostResponse>` | `200`, `400`, `401` |
| `POST` | `/api/posts/{postId}/like` | Authorize | — | `PostLikeToggleResponse` | `200`, `400`, `401`, `404` |
| `GET` | `/api/posts/{postId}/likes` | AllowAnonymous | — | `PostLikesResponse` | `200`, `400`, `404` |
| `POST` | `/api/posts/{postId}/save` | Authorize | — | `PostSaveToggleResponse` | `200`, `400`, `401`, `404` |
| `GET` | `/api/posts/{postId}/poll` | AllowAnonymous | — | `PollResponse` | `200`, `400`, `404` |

### Comments (`/api/comments`)
| Method | Route | Auth | Request | Response DTO | Codes |
|---|---|---|---|---|---|
| `PUT` | `/api/comments/{commentId}` | Authorize | `UpdateCommentRequest` | `CommentResponse` | `200`, `400`, `401`, `403`, `404` |
| `DELETE` | `/api/comments/{commentId}` | Authorize | — | — | `204`, `400`, `401`, `403`, `404` |
| `POST` | `/api/comments/{commentId}/like` | Authorize | — | `CommentLikeToggleResponse` | `200`, `400`, `401`, `404` |

### Polls (`/api/polls`)
| Method | Route | Auth | Request | Response DTO | Codes |
|---|---|---|---|---|---|
| `GET` | `/api/polls/{pollId}` | AllowAnonymous | — | `PollResponse` | `200`, `400`, `404` |
| `GET` | `/api/polls/{pollId}/results` | AllowAnonymous | — | `PollResponse` | `200`, `400`, `404` |
| `POST` | `/api/polls/{pollId}/vote` | Authorize | `VotePollRequest` | `PollResponse` | `201`, `400`, `401`, `404`, `409` |
| `DELETE` | `/api/polls/{pollId}/vote` | Authorize | — | — | `204`, `400`, `401`, `404` |

**Example `CreatePostRequest` (`POST /api/posts`) & `PostResponse`:**
```json
{
  "section": "Study",
  "type": "Post",
  "communityId": null,
  "branchId": null,
  "text": "Finished 50 minutes of SQL tuning!",
  "tags": ["sql", "study"],
  "achievementMinutes": 50,
  "achievementTask": "SQL Tuning",
  "achievementStreak": 3
}
```
```json
{
  "id": "66666666-6666-6666-6666-666666666666",
  "authorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "authorDisplayName": "Ahmed",
  "authorUserName": "ahmed_dev",
  "section": "Study",
  "type": "Post",
  "communityId": null,
  "communityNameAr": null,
  "communityNameEn": null,
  "branchId": null,
  "branchNameAr": null,
  "branchNameEn": null,
  "text": "Finished 50 minutes of SQL tuning!",
  "tags": ["sql", "study"],
  "media": [],
  "achievementMinutes": 50,
  "achievementTask": "SQL Tuning",
  "achievementStreak": 3,
  "liveStatus": null,
  "liveStartedAtUtc": null,
  "liveEndedAtUtc": null,
  "liveThumbnailMediaId": null,
  "liveIsRecorded": null,
  "commentCount": 0,
  "likeCount": 0,
  "saveCount": 0,
  "createdAtUtc": "2026-12-06T18:00:00Z",
  "updatedAtUtc": null
}
```

---

## 9. Media (`/api/media`)

| Method | Route | Auth | Query / Form | Response | Codes |
|---|---|---|---|---|---|
| `POST` | `/api/media/upload` | Authorize | `multipart/form-data`: `file`, `purpose?` (`General`), `visibility?`, `durationSeconds?` (`1..86400`) | `MediaFileResponse` | `201`, `400`, `401`, `403` |
| `GET` | `/api/media/mine` | Authorize | `page=1`, `pageSize=20`, `purpose?` | `PagedResponse<MediaFileResponse>` | `200`, `400`, `401` |
| `GET` | `/api/media/{mediaId}` | AllowAnonymous | — | `MediaFileResponse` | `200`, `400`, `401`, `403`, `404` |
| `GET` | `/api/media/{mediaId}/content` | AllowAnonymous | — | Binary stream (`Accept-Ranges`, `X-Content-Type-Options: nosniff`) | `200`, `206`, `400`, `401`, `403`, `404` |
| `DELETE` | `/api/media/{mediaId}` | Authorize | — | — | `204`, `400`, `401`, `403`, `404`, `409` |

### Upload Rules & `multipart/form-data`
- Do **not** set `Content-Type: application/json`; let the browser `FormData` set `multipart/form-data; boundary=...`.
- Request body cap: `65 MB`.
- Allowed file types & max sizes (validated by extension, MIME, and file header magic bytes):
  - **Images (`10 MB`):** `.jpg`, `.jpeg`, `.png`, `.webp`, `.gif`
  - **Audio (`15 MB`):** `.mp3`, `.wav`, `.ogg`, `.m4a`
  - **Video (`60 MB`):** `.mp4`, `.webm`
  - **Documents (`10 MB`):** `.pdf`
- Allowed `purpose` values: `General`, `Avatar`, `ProfileCover`, `PostAttachment`, `LiveThumbnail`, `BadgeProof`, `ExamQuestionImage`, `CourseLessonVideo`, `LibraryAsset`.
- Standard users must upload with `visibility` omitted or `"Private"` (only `"Admin"` may upload directly as `"Public"`; `"BadgeProof"` is always `"Private"`).

**Example `MediaFileResponse`:**
```json
{
  "id": "11111111-1111-1111-1111-111111111111",
  "ownerUserId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "purpose": "Avatar",
  "visibility": "Private",
  "originalFileName": "avatar.png",
  "contentType": "image/png",
  "sizeBytes": 24512,
  "durationSeconds": null,
  "contentUrl": "/api/media/11111111-1111-1111-1111-111111111111/content",
  "createdAtUtc": "2026-12-06T18:05:00Z"
}
```

---

## 10. Notifications (`/api/notifications`)

All routes require `[Authorize]`.

| Method | Route | Query | Response DTO | Codes |
|---|---|---|---|---|
| `GET` | `/api/notifications` | `page=1`, `pageSize=20`, `section?` (`Study`/`Social`), `unreadOnly?` (`bool`) | `PagedResponse<NotificationResponse>` | `200`, `400`, `401` |
| `GET` | `/api/notifications/unread-count` | — | `UnreadNotificationCountResponse` | `200`, `401` |
| `GET` | `/api/notifications/{notificationId}` | — | `NotificationResponse` | `200`, `400`, `401`, `404` |
| `POST` | `/api/notifications/{notificationId}/read` | — | `NotificationResponse` | `200`, `400`, `401`, `404` |
| `POST` | `/api/notifications/read-all` | `section?` (`Study`/`Social`) | `MarkAllNotificationsReadResponse` | `200`, `400`, `401` |

**Example `NotificationResponse`:**
```json
{
  "id": "77777777-7777-7777-7777-777777777777",
  "type": "PostLike",
  "section": "Study",
  "actor": {
    "id": "88888888-8888-8888-8888-888888888888",
    "userName": "omar_codes",
    "displayName": "Omar",
    "avatarMediaId": null
  },
  "title": "Finished 50 minutes of SQL tuning!",
  "i18nKey": "notifications.types.postLike",
  "link": "/study/post/66666666-6666-6666-6666-666666666666",
  "postId": "66666666-6666-6666-6666-666666666666",
  "commentId": null,
  "studyRoomId": null,
  "isRead": false,
  "createdAtUtc": "2026-12-06T18:10:00Z",
  "readAtUtc": null
}
```
- `type` values: `PostLike`, `PostComment`, `CommentReply`, `CommentLike`, `PollVote`.
- If the actor account was soft-deleted/deactivated, `actor` is `null` while the notification remains readable.

---

## 11. Study Rooms & Chat (`/api/study-rooms`)

All routes require `[Authorize]`.

| Method | Route | Query / Request | Response DTO | Codes |
|---|---|---|---|---|
| `GET` | `/api/study-rooms` | `page=1`, `pageSize=20`, `status?` (`Live`/`Ended`), `mineOnly=false` | `PagedResponse<StudyRoomSummaryResponse>` | `200`, `400`, `401` |
| `GET` | `/api/study-rooms/{roomId}` | — | `StudyRoomDetailResponse` | `200`, `400`, `401`, `404` |
| `POST` | `/api/study-rooms` | `CreateStudyRoomRequest` | `StudyRoomDetailResponse` | `201`, `400`, `401` |
| `POST` | `/api/study-rooms/{roomId}/join` | `JoinStudyRoomRequest?` | `StudyRoomParticipantResponse` | `200`, `400`, `401`, `404`, `409` |
| `POST` | `/api/study-rooms/{roomId}/leave` | — | — | `204`, `400`, `401`, `404` |
| `POST` | `/api/study-rooms/{roomId}/end` | — | `StudyRoomDetailResponse` | `200`, `400`, `401`, `403`, `404` |
| `GET` | `/api/study-rooms/{roomId}/messages` | `page=1`, `pageSize=50` | `PagedResponse<StudyRoomMessageResponse>` | `200`, `400`, `401`, `403`, `404` |
| `POST` | `/api/study-rooms/{roomId}/messages` | `CreateStudyRoomMessageRequest` | `StudyRoomMessageResponse` | `201`, `400`, `401`, `403`, `404`, `409` |

**Example `CreateStudyRoomRequest` (`POST /api/study-rooms`):**
```json
{
  "title": "Deep Work Sprint",
  "focusMinutes": 50,
  "breakMinutes": 10,
  "isRecorded": false,
  "isCameraEnabled": false,
  "isMicrophoneEnabled": false
}
```
- Allowed `(focusMinutes, breakMinutes)` pairs: `(25, 5)`, `(50, 10)`, `(90, 15)`.
- `GET /api/study-rooms/{roomId}/messages` orders newest first (`createdAtUtc DESC, id DESC`). Text max length is `200` characters.

---

## 12. Search (`/api/search`)

All routes use `[AllowAnonymous]` (applying mutual `Block` and `Community`/`Branch` membership filtering when authenticated). `q` is required (`1..100` non-whitespace characters).

| Method | Route | Query | Response DTO | Codes |
|---|---|---|---|---|
| `GET` | `/api/search` | `q`, `page=1`, `pageSize=10` | `GlobalSearchResponse` | `200`, `400` |
| `GET` | `/api/search/users` | `q`, `page=1`, `pageSize=20` | `PagedResponse<UserSearchResultResponse>` | `200`, `400` |
| `GET` | `/api/search/posts` | `q`, `page=1`, `pageSize=20`, `section?`, `type?` | `PagedResponse<PostResponse>` | `200`, `400` |
| `GET` | `/api/search/communities` | `q`, `page=1`, `pageSize=20` | `CommunitySearchResponse` | `200`, `400` |
| `GET` | `/api/search/courses` | `q`, `page=1`, `pageSize=20` | `PagedResponse<CourseResponse>` | `200`, `400` |

**Example `GlobalSearchResponse` (`GET /api/search?q=sql`):**
```json
{
  "query": "sql",
  "users": { "items": [], "page": 1, "pageSize": 10, "totalCount": 0, "totalPages": 0, "hasNextPage": false, "hasPreviousPage": false },
  "posts": { "items": [], "page": 1, "pageSize": 10, "totalCount": 0, "totalPages": 0, "hasNextPage": false, "hasPreviousPage": false },
  "communities": { "items": [], "page": 1, "pageSize": 10, "totalCount": 0, "totalPages": 0, "hasNextPage": false, "hasPreviousPage": false },
  "branches": { "items": [], "page": 1, "pageSize": 10, "totalCount": 0, "totalPages": 0, "hasNextPage": false, "hasPreviousPage": false },
  "courses": { "items": [], "page": 1, "pageSize": 10, "totalCount": 0, "totalPages": 0, "hasNextPage": false, "hasPreviousPage": false }
}
```
