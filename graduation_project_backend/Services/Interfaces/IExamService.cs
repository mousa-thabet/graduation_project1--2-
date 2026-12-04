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
        CancellationToken cancellationToken = default);

    Task<ExamAttemptDetailResponse?> StartAttemptAsync(
        Guid userId,
        Guid examId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MyExamAttemptResponse>> GetMyAttemptsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ExamAttemptReadResult> GetAttemptByIdAsync(
        Guid userId,
        Guid attemptId,
        CancellationToken cancellationToken = default);

    Task<ExamSubmitResult> SubmitAttemptAsync(
        Guid userId,
        Guid attemptId,
        SubmitExamAttemptRequest request,
        CancellationToken cancellationToken = default);

    Task<ExamResultReadResult> GetAttemptResultAsync(
        Guid userId,
        Guid attemptId,
        CancellationToken cancellationToken = default);
}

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
    NotSubmittedYet
}

public sealed record ExamResultReadResult(
    ExamResultReadStatus Status,
    ExamAttemptResultResponse? Result);
