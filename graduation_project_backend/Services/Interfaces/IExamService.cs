using graduation_project_backend.DTOs.Exam;

namespace graduation_project_backend.Services.Interfaces;

public interface IExamService
{
    Task<IReadOnlyList<ExamSummaryResponse>> GetExamsAsync(
        Guid? communityId = null,
        Guid? branchId = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<ExamDetailResponse?> GetExamByIdAsync(
        Guid examId,
        CancellationToken cancellationToken = default)
        => GetExamByIdAsync(examId, null, false, cancellationToken);

    Task<ExamDetailResponse?> GetExamByIdAsync(
        Guid examId,
        Guid? currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ExamAttemptDetailResponse?> StartAttemptAsync(
        Guid userId,
        Guid examId,
        CancellationToken cancellationToken = default);

    Task<ExamStartResult> StartExamAttemptAsync(
        Guid userId,
        Guid examId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MyExamAttemptResponse>> GetMyAttemptsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ExamAttemptReadResult> GetAttemptByIdAsync(
        Guid userId,
        Guid attemptId,
        CancellationToken cancellationToken = default)
        => GetAttemptByIdAsync(userId, attemptId, false, cancellationToken);

    Task<ExamAttemptReadResult> GetAttemptByIdAsync(
        Guid userId,
        Guid attemptId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ExamSubmitResult> SubmitAttemptAsync(
        Guid userId,
        Guid attemptId,
        SubmitExamAttemptRequest request,
        CancellationToken cancellationToken = default);

    Task<ExamResultReadResult> GetAttemptResultAsync(
        Guid userId,
        Guid attemptId,
        CancellationToken cancellationToken = default)
        => GetAttemptResultAsync(userId, attemptId, false, cancellationToken);

    Task<ExamResultReadResult> GetAttemptResultAsync(
        Guid userId,
        Guid attemptId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExamSummaryResponse>> GetMyAuthoredExamsAsync(
        Guid authorId,
        Guid? communityId = null,
        Guid? branchId = null,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExamSummaryResponse>> GetAllExamsForAdminAsync(
        Guid? communityId = null,
        Guid? branchId = null,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<ExamAuthoringReadResult> GetExamForAuthoringAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ExamAuthoringMutationResult> CreateExamAsync(
        Guid authorId,
        bool isAdmin,
        SaveExamRequest request,
        CancellationToken cancellationToken = default);

    Task<ExamAuthoringMutationResult> UpdateExamAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        SaveExamRequest request,
        CancellationToken cancellationToken = default);

    Task<ExamDeleteStatus> DeleteExamAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ExamQuestionMutationResult> AddQuestionAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        SaveExamQuestionRequest request,
        CancellationToken cancellationToken = default);

    Task<ExamQuestionMutationResult> UpdateQuestionAsync(
        Guid examId,
        Guid questionId,
        Guid actorUserId,
        bool isAdmin,
        SaveExamQuestionRequest request,
        CancellationToken cancellationToken = default);

    Task<ExamQuestionDeleteStatus> DeleteQuestionAsync(
        Guid examId,
        Guid questionId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ExamAuthoringMutationResult> PublishExamAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ExamAuthoringMutationResult> UnpublishExamAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ExamAttemptsOverviewResult> GetExamAttemptsForAuthorAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExamAuthorAttemptItemResponse>> GetAllAttemptsForAdminAsync(
        Guid? examId = null,
        string? search = null,
        CancellationToken cancellationToken = default);
}

public enum ExamStartStatus
{
    Succeeded,
    NotFound,
    NotStartedYet,
    ScheduleEnded,
    MaxAttemptsReached
}

public sealed record ExamStartResult(
    ExamStartStatus Status,
    ExamAttemptDetailResponse? Attempt,
    string? ErrorMessage = null);

public enum ExamAttemptAccessStatus
{
    Succeeded,
    NotFound,
    Forbidden
}

public sealed record ExamAttemptReadResult(
    ExamAttemptAccessStatus Status,
    ExamAttemptDetailResponse? Attempt);

public enum ExamSubmitStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    AlreadySubmitted,
    Expired,
    InvalidSubmission
}

public sealed record ExamSubmitResult(
    ExamSubmitStatus Status,
    ExamAttemptResultResponse? Result,
    string? ErrorMessage = null);

public enum ExamResultReadStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    NotSubmittedYet,
    ResultsHidden
}

public sealed record ExamResultReadResult(
    ExamResultReadStatus Status,
    ExamAttemptResultResponse? Result,
    string? ErrorMessage = null);

public enum ExamAuthoringStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    InvalidInput,
    Conflict
}

public sealed record ExamAuthoringReadResult(
    ExamAuthoringStatus Status,
    AuthorExamDetailResponse? Exam,
    string? ErrorMessage = null);

public sealed record ExamAuthoringMutationResult(
    ExamAuthoringStatus Status,
    AuthorExamDetailResponse? Exam,
    string? ErrorMessage = null);

public enum ExamDeleteStatus
{
    Succeeded,
    NotFound,
    Forbidden
}

public sealed record ExamQuestionMutationResult(
    ExamAuthoringStatus Status,
    AuthorExamQuestionResponse? Question,
    string? ErrorMessage = null);

public enum ExamQuestionDeleteStatus
{
    Succeeded,
    NotFound,
    Forbidden,
    Conflict
}

public sealed record ExamAttemptsOverviewResult(
    ExamAuthoringStatus Status,
    ExamAttemptsOverviewResponse? Overview,
    string? ErrorMessage = null);
