using System.Linq.Expressions;
using System.Text.Json;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Exam;
using graduation_project_backend.Models.Course;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class ExamService : IExamService
{
    private const int MaxTitleLength = 80;
    private const int MaxDescriptionLength = 300;
    private const int MinDurationMinutes = 1;
    private const int MaxDurationMinutes = 300;
    private const int MaxQuestionsPerExam = 100;
    private const int MaxQuestionTextLength = 600;
    private const int MaxExplanationLength = 600;
    private const int MaxCodeLength = 12000;
    private const int MaxTableJsonLength = 12000;
    private const int MaxOptionTextLength = 200;
    private const int MaxAcceptedAnswerLength = 200;
    private const int MaxAcceptedAnswersCount = 10;
    private const int MaxTextAnswerLength = 1000;

    private readonly ApplicationDbContext _dbContext;

    private static readonly Expression<Func<Exam, bool>> AvailableExamFilter =
        exam => exam.DeletedAtUtc == null
            && exam.Status == ExamStatus.Published
            && exam.Community.IsActive
            && (exam.BranchId == null || exam.Branch!.IsActive)
            && exam.Versions.Any(version => version.Questions.Any());

    public ExamService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ExamSummaryResponse>> GetExamsAsync(
        Guid? communityId = null,
        Guid? branchId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Exam> query = _dbContext.Exams
            .AsNoTracking()
            .Where(AvailableExamFilter);

        return await QueryExamSummariesAsync(query, communityId, branchId, null, search, cancellationToken);
    }

    public async Task<IReadOnlyList<ExamSummaryResponse>> GetMyAuthoredExamsAsync(
        Guid authorId,
        Guid? communityId = null,
        Guid? branchId = null,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        ExamStatus? parsedStatus = ParseStatusFilter(status);
        if (!string.IsNullOrWhiteSpace(status) && parsedStatus is null)
        {
            return [];
        }

        IQueryable<Exam> query = _dbContext.Exams
            .AsNoTracking()
            .Where(exam => exam.DeletedAtUtc == null && exam.AuthorId == authorId);

        return await QueryExamSummariesAsync(query, communityId, branchId, parsedStatus, search, cancellationToken);
    }

    public async Task<IReadOnlyList<ExamSummaryResponse>> GetAllExamsForAdminAsync(
        Guid? communityId = null,
        Guid? branchId = null,
        string? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        ExamStatus? parsedStatus = ParseStatusFilter(status);
        if (!string.IsNullOrWhiteSpace(status) && parsedStatus is null)
        {
            return [];
        }

        IQueryable<Exam> query = _dbContext.Exams
            .AsNoTracking()
            .Where(exam => exam.DeletedAtUtc == null);

        return await QueryExamSummariesAsync(query, communityId, branchId, parsedStatus, search, cancellationToken);
    }

    public Task<ExamDetailResponse?> GetExamByIdAsync(
        Guid examId,
        CancellationToken cancellationToken = default)
        => GetExamByIdAsync(examId, null, false, cancellationToken);

    public async Task<ExamDetailResponse?> GetExamByIdAsync(
        Guid examId,
        Guid? currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.Exams
            .AsNoTracking()
            .Where(item => item.Id == examId
                && item.DeletedAtUtc == null
                && item.Community.IsActive
                && (item.BranchId == null || item.Branch!.IsActive)
                && (item.Status == ExamStatus.Published
                    || isAdmin
                    || (currentUserId.HasValue && item.AuthorId == currentUserId.Value)))
            .Select(item => new
            {
                item.Id,
                item.AuthorId,
                AuthorDisplayName = item.Author.DisplayName,
                AuthorUserName = item.Author.UserName ?? string.Empty,
                item.CommunityId,
                CommunityNameAr = item.Community.NameAr,
                CommunityNameEn = item.Community.NameEn,
                item.BranchId,
                BranchNameAr = item.Branch != null ? item.Branch.NameAr : null,
                BranchNameEn = item.Branch != null ? item.Branch.NameEn : null,
                item.CourseId,
                CourseTitle = item.Course != null ? item.Course.Title : null,
                Status = item.Status.ToString(),
                item.MaxAttempts,
                item.StartsAtUtc,
                item.EndsAtUtc,
                item.ShowResultsImmediately,
                item.ShowCorrectAnswers,
                item.CreatedAtUtc,
                item.UpdatedAtUtc,
                item.PublishedAtUtc,
                AttemptCount = item.Attempts.Count(),
                LatestVersion = item.Versions
                    .OrderByDescending(version => version.VersionNumber)
                    .Select(version => new
                    {
                        version.Id,
                        version.VersionNumber,
                        version.Title,
                        version.Description,
                        version.DurationMinutes,
                        version.TotalPoints,
                        version.PassingScore,
                        QuestionCount = version.Questions.Count(),
                        ComputedTotalPoints = version.Questions.Sum(q => q.Points)
                    })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (exam?.LatestVersion is null)
        {
            return null;
        }

        var isAuthorOrAdmin = isAdmin || (currentUserId.HasValue && exam.AuthorId == currentUserId.Value);
        if (!isAuthorOrAdmin && exam.LatestVersion.QuestionCount <= 0)
        {
            return null;
        }

        var questions = await QueryQuestionsForVersionAsync(exam.LatestVersion.Id, cancellationToken);
        var totalPoints = exam.LatestVersion.TotalPoints > 0
            ? exam.LatestVersion.TotalPoints
            : exam.LatestVersion.ComputedTotalPoints;

        return new ExamDetailResponse
        {
            Id = exam.Id,
            AuthorId = exam.AuthorId,
            AuthorDisplayName = exam.AuthorDisplayName,
            AuthorUserName = exam.AuthorUserName,
            CommunityId = exam.CommunityId,
            CommunityNameAr = exam.CommunityNameAr,
            CommunityNameEn = exam.CommunityNameEn,
            BranchId = exam.BranchId,
            BranchNameAr = exam.BranchNameAr,
            BranchNameEn = exam.BranchNameEn,
            CourseId = exam.CourseId,
            CourseTitle = exam.CourseTitle,
            Status = exam.Status,
            LatestVersionId = exam.LatestVersion.Id,
            VersionNumber = exam.LatestVersion.VersionNumber,
            Title = exam.LatestVersion.Title,
            Description = exam.LatestVersion.Description,
            DurationMinutes = exam.LatestVersion.DurationMinutes,
            TotalPoints = totalPoints,
            PassingScore = exam.LatestVersion.PassingScore,
            MaxAttempts = exam.MaxAttempts,
            StartsAtUtc = exam.StartsAtUtc,
            EndsAtUtc = exam.EndsAtUtc,
            ShowResultsImmediately = exam.ShowResultsImmediately,
            ShowCorrectAnswers = exam.ShowCorrectAnswers,
            QuestionCount = exam.LatestVersion.QuestionCount,
            AttemptCount = exam.AttemptCount,
            CreatedAtUtc = exam.CreatedAtUtc,
            UpdatedAtUtc = exam.UpdatedAtUtc,
            PublishedAtUtc = exam.PublishedAtUtc,
            Questions = questions
        };
    }

    public async Task<ExamAuthoringReadResult> GetExamForAuthoringAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.Exams
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == examId && item.DeletedAtUtc == null, cancellationToken);

        if (exam is null)
        {
            return new ExamAuthoringReadResult(ExamAuthoringStatus.NotFound, null, "Exam not found.");
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return new ExamAuthoringReadResult(ExamAuthoringStatus.Forbidden, null, "You do not have permission to manage this exam.");
        }

        var detail = await LoadAuthorExamDetailAsync(examId, cancellationToken);
        return detail is null
            ? new ExamAuthoringReadResult(ExamAuthoringStatus.NotFound, null, "Exam not found.")
            : new ExamAuthoringReadResult(ExamAuthoringStatus.Succeeded, detail);
    }

    public async Task<ExamAuthoringMutationResult> CreateExamAsync(
        Guid authorId,
        bool isAdmin,
        SaveExamRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "Exam payload is required.");
        }

        var settingsValidation = await ValidateExamSettingsAsync(request, isCreate: true, cancellationToken);
        if (!settingsValidation.IsValid)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, settingsValidation.ErrorMessage);
        }

        var preparedQuestions = new List<PreparedQuestion>();
        if (request.Questions is not null)
        {
            var questionValidation = await ValidateAndPrepareQuestionsAsync(
                request.Questions,
                authorId,
                isAdmin,
                cancellationToken);
            if (!questionValidation.IsValid)
            {
                return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, questionValidation.ErrorMessage);
            }

            preparedQuestions = questionValidation.Questions;
        }

        var totalPoints = preparedQuestions.Sum(q => q.Points);
        if (settingsValidation.PassingScore.HasValue
            && preparedQuestions.Count > 0
            && settingsValidation.PassingScore.Value > totalPoints)
        {
            return new ExamAuthoringMutationResult(
                ExamAuthoringStatus.InvalidInput,
                null,
                $"PassingScore cannot exceed total points ({totalPoints}).");
        }

        var desiredStatus = settingsValidation.RequestedStatus ?? ExamStatus.Draft;
        if (desiredStatus == ExamStatus.Published && preparedQuestions.Count == 0)
        {
            return new ExamAuthoringMutationResult(
                ExamAuthoringStatus.InvalidInput,
                null,
                "An exam must contain at least one valid question before publishing.");
        }

        var nowUtc = DateTime.UtcNow;
        var examId = Guid.NewGuid();
        var versionId = Guid.NewGuid();

        var exam = new Exam
        {
            Id = examId,
            AuthorId = authorId,
            CommunityId = request.CommunityId,
            BranchId = request.BranchId,
            CourseId = request.CourseId,
            Status = desiredStatus,
            MaxAttempts = request.MaxAttempts,
            StartsAtUtc = settingsValidation.StartsAtUtc,
            EndsAtUtc = settingsValidation.EndsAtUtc,
            ShowResultsImmediately = request.ShowResultsImmediately,
            ShowCorrectAnswers = request.ShowCorrectAnswers,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc,
            PublishedAtUtc = desiredStatus == ExamStatus.Published ? nowUtc : null
        };

        var version = new ExamVersion
        {
            Id = versionId,
            ExamId = examId,
            VersionNumber = 1,
            Title = settingsValidation.Title,
            Description = settingsValidation.Description,
            DurationMinutes = request.DurationMinutes,
            TotalPoints = totalPoints,
            PassingScore = settingsValidation.PassingScore,
            CreatedAtUtc = nowUtc
        };

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        _dbContext.Exams.Add(exam);
        _dbContext.ExamVersions.Add(version);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await InsertPreparedQuestionsAsync(version.Id, preparedQuestions, cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var created = await LoadAuthorExamDetailAsync(exam.Id, cancellationToken);
        return new ExamAuthoringMutationResult(ExamAuthoringStatus.Succeeded, created);
    }

    public async Task<ExamAuthoringMutationResult> UpdateExamAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        SaveExamRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "Exam payload is required.");
        }

        var exam = await _dbContext.Exams
            .FirstOrDefaultAsync(item => item.Id == examId && item.DeletedAtUtc == null, cancellationToken);

        if (exam is null)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.NotFound, null, "Exam not found.");
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return new ExamAuthoringMutationResult(
                ExamAuthoringStatus.Forbidden,
                null,
                "You do not have permission to modify this exam.");
        }

        var settingsValidation = await ValidateExamSettingsAsync(request, isCreate: false, cancellationToken);
        if (!settingsValidation.IsValid)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, settingsValidation.ErrorMessage);
        }

        var latestVersion = await _dbContext.ExamVersions
            .Where(version => version.ExamId == exam.Id)
            .OrderByDescending(version => version.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestVersion is null)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.NotFound, null, "Exam version not found.");
        }

        List<PreparedQuestion>? preparedQuestions = null;
        if (request.Questions is not null)
        {
            var questionValidation = await ValidateAndPrepareQuestionsAsync(
                request.Questions,
                actorUserId,
                isAdmin,
                cancellationToken);
            if (!questionValidation.IsValid)
            {
                return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, questionValidation.ErrorMessage);
            }

            preparedQuestions = questionValidation.Questions;
        }

        var existingQuestions = await _dbContext.ExamQuestions
            .AsNoTracking()
            .Where(q => q.ExamVersionId == latestVersion.Id)
            .Include(q => q.Options)
            .OrderBy(q => q.DisplayOrder)
            .ToListAsync(cancellationToken);

        var nextQuestionCount = preparedQuestions?.Count ?? existingQuestions.Count;
        var nextTotalPoints = preparedQuestions?.Sum(q => q.Points)
            ?? (latestVersion.TotalPoints > 0 ? latestVersion.TotalPoints : existingQuestions.Sum(q => q.Points));

        if (settingsValidation.PassingScore.HasValue
            && nextQuestionCount > 0
            && settingsValidation.PassingScore.Value > nextTotalPoints)
        {
            return new ExamAuthoringMutationResult(
                ExamAuthoringStatus.InvalidInput,
                null,
                $"PassingScore cannot exceed total points ({nextTotalPoints}).");
        }

        var nextStatus = settingsValidation.RequestedStatus ?? exam.Status;
        if (nextStatus == ExamStatus.Published && nextQuestionCount == 0)
        {
            return new ExamAuthoringMutationResult(
                ExamAuthoringStatus.InvalidInput,
                null,
                "A published exam must contain at least one valid question.");
        }

        var latestVersionHasAttempts = await _dbContext.ExamAttempts
            .AsNoTracking()
            .AnyAsync(attempt => attempt.ExamVersionId == latestVersion.Id, cancellationToken);

        var versionFieldsChanged = !string.Equals(latestVersion.Title, settingsValidation.Title, StringComparison.Ordinal)
            || !string.Equals(latestVersion.Description, settingsValidation.Description, StringComparison.Ordinal)
            || latestVersion.DurationMinutes != request.DurationMinutes
            || latestVersion.PassingScore != settingsValidation.PassingScore;

        var nowUtc = DateTime.UtcNow;

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        exam.CommunityId = request.CommunityId;
        exam.BranchId = request.BranchId;
        exam.CourseId = request.CourseId;
        exam.MaxAttempts = request.MaxAttempts;
        exam.StartsAtUtc = settingsValidation.StartsAtUtc;
        exam.EndsAtUtc = settingsValidation.EndsAtUtc;
        exam.ShowResultsImmediately = request.ShowResultsImmediately;
        exam.ShowCorrectAnswers = request.ShowCorrectAnswers;
        exam.Status = nextStatus;
        if (nextStatus == ExamStatus.Published && !exam.PublishedAtUtc.HasValue)
        {
            exam.PublishedAtUtc = nowUtc;
        }
        exam.UpdatedAtUtc = nowUtc;

        if (latestVersionHasAttempts && (preparedQuestions is not null || versionFieldsChanged))
        {
            // Preserve all historical attempts against the previous ExamVersionId by creating a new version.
            var newVersion = new ExamVersion
            {
                Id = Guid.NewGuid(),
                ExamId = exam.Id,
                VersionNumber = latestVersion.VersionNumber + 1,
                Title = settingsValidation.Title,
                Description = settingsValidation.Description,
                DurationMinutes = request.DurationMinutes,
                TotalPoints = nextTotalPoints,
                PassingScore = settingsValidation.PassingScore,
                CreatedAtUtc = nowUtc
            };

            _dbContext.ExamVersions.Add(newVersion);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var questionsToInsert = preparedQuestions ?? CloneExistingQuestionsAsPrepared(existingQuestions);
            await InsertPreparedQuestionsAsync(newVersion.Id, questionsToInsert, cancellationToken);
        }
        else
        {
            latestVersion.Title = settingsValidation.Title;
            latestVersion.Description = settingsValidation.Description;
            latestVersion.DurationMinutes = request.DurationMinutes;
            latestVersion.PassingScore = settingsValidation.PassingScore;

            if (preparedQuestions is not null)
            {
                await ReplaceQuestionsOnVersionAsync(latestVersion.Id, preparedQuestions, cancellationToken);
                latestVersion.TotalPoints = nextTotalPoints;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var updated = await LoadAuthorExamDetailAsync(exam.Id, cancellationToken);
        return new ExamAuthoringMutationResult(ExamAuthoringStatus.Succeeded, updated);
    }

    public async Task<ExamDeleteStatus> DeleteExamAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.Exams
            .FirstOrDefaultAsync(item => item.Id == examId && item.DeletedAtUtc == null, cancellationToken);

        if (exam is null)
        {
            return ExamDeleteStatus.NotFound;
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return ExamDeleteStatus.Forbidden;
        }

        var nowUtc = DateTime.UtcNow;
        exam.DeletedAtUtc = nowUtc;
        exam.UpdatedAtUtc = nowUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ExamDeleteStatus.Succeeded;
    }

    public async Task<ExamQuestionMutationResult> AddQuestionAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        SaveExamQuestionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.InvalidInput, null, "Question payload is required.");
        }

        var exam = await _dbContext.Exams
            .FirstOrDefaultAsync(item => item.Id == examId && item.DeletedAtUtc == null, cancellationToken);

        if (exam is null)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.NotFound, null, "Exam not found.");
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.Forbidden, null, "You do not have permission to modify this exam.");
        }

        var latestVersion = await _dbContext.ExamVersions
            .Where(version => version.ExamId == exam.Id)
            .OrderByDescending(version => version.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestVersion is null)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.NotFound, null, "Exam version not found.");
        }

        if (await _dbContext.ExamAttempts.AsNoTracking().AnyAsync(a => a.ExamVersionId == latestVersion.Id, cancellationToken))
        {
            return new ExamQuestionMutationResult(
                ExamAuthoringStatus.Conflict,
                null,
                "Cannot add or edit questions directly on a version that already has student attempts.");
        }

        var existingCount = await _dbContext.ExamQuestions
            .AsNoTracking()
            .CountAsync(q => q.ExamVersionId == latestVersion.Id, cancellationToken);

        if (existingCount >= MaxQuestionsPerExam)
        {
            return new ExamQuestionMutationResult(
                ExamAuthoringStatus.InvalidInput,
                null,
                $"An exam cannot contain more than {MaxQuestionsPerExam} questions.");
        }

        var validation = await ValidateAndPrepareSingleQuestionAsync(
            request,
            existingCount + 1,
            actorUserId,
            isAdmin,
            cancellationToken);
        if (!validation.IsValid)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.InvalidInput, null, validation.ErrorMessage);
        }

        var prepared = validation.Question!;

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        // Place at end first, then resequence if caller requested an earlier displayOrder
        var currentQuestions = await _dbContext.ExamQuestions
            .Where(q => q.ExamVersionId == latestVersion.Id)
            .OrderBy(q => q.DisplayOrder)
            .ToListAsync(cancellationToken);

        var targetOrder = request.DisplayOrder.HasValue
            ? Math.Clamp(request.DisplayOrder.Value, 1, currentQuestions.Count + 1)
            : currentQuestions.Count + 1;

        if (targetOrder <= currentQuestions.Count)
        {
            for (var i = currentQuestions.Count - 1; i >= targetOrder - 1; i--)
            {
                currentQuestions[i].DisplayOrder += 1;
            }
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        prepared.DisplayOrder = targetOrder;
        var insertedIds = await InsertPreparedQuestionsAsync(latestVersion.Id, [prepared], cancellationToken);

        latestVersion.TotalPoints = currentQuestions.Sum(q => q.Points) + prepared.Points;
        exam.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var createdQuestion = await LoadAuthorQuestionByIdAsync(insertedIds[0], cancellationToken);
        return new ExamQuestionMutationResult(ExamAuthoringStatus.Succeeded, createdQuestion);
    }

    public async Task<ExamQuestionMutationResult> UpdateQuestionAsync(
        Guid examId,
        Guid questionId,
        Guid actorUserId,
        bool isAdmin,
        SaveExamQuestionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.InvalidInput, null, "Question payload is required.");
        }

        var exam = await _dbContext.Exams
            .FirstOrDefaultAsync(item => item.Id == examId && item.DeletedAtUtc == null, cancellationToken);

        if (exam is null)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.NotFound, null, "Exam not found.");
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.Forbidden, null, "You do not have permission to modify this exam.");
        }

        var latestVersion = await _dbContext.ExamVersions
            .Where(version => version.ExamId == exam.Id)
            .OrderByDescending(version => version.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestVersion is null)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.NotFound, null, "Exam version not found.");
        }

        var question = await _dbContext.ExamQuestions
            .Include(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == questionId && q.ExamVersionId == latestVersion.Id, cancellationToken);

        if (question is null)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.NotFound, null, "Question not found.");
        }

        if (await _dbContext.ExamAttempts.AsNoTracking().AnyAsync(a => a.ExamVersionId == latestVersion.Id, cancellationToken))
        {
            return new ExamQuestionMutationResult(
                ExamAuthoringStatus.Conflict,
                null,
                "Questions cannot be modified directly after student attempts have started.");
        }

        var validation = await ValidateAndPrepareSingleQuestionAsync(
            request,
            question.DisplayOrder,
            actorUserId,
            isAdmin,
            cancellationToken);
        if (!validation.IsValid)
        {
            return new ExamQuestionMutationResult(ExamAuthoringStatus.InvalidInput, null, validation.ErrorMessage);
        }

        var prepared = validation.Question!;

        var allQuestions = await _dbContext.ExamQuestions
            .Where(q => q.ExamVersionId == latestVersion.Id)
            .OrderBy(q => q.DisplayOrder)
            .ToListAsync(cancellationToken);

        var nextTotalPoints = allQuestions.Where(q => q.Id != question.Id).Sum(q => q.Points) + prepared.Points;
        if (latestVersion.PassingScore.HasValue && latestVersion.PassingScore.Value > nextTotalPoints)
        {
            return new ExamQuestionMutationResult(
                ExamAuthoringStatus.InvalidInput,
                null,
                $"Total points ({nextTotalPoints}) cannot become less than PassingScore ({latestVersion.PassingScore.Value}).");
        }

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        // Break circular FK before replacing options
        question.CorrectOptionId = null;
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (question.Options.Count > 0)
        {
            _dbContext.ExamQuestionOptions.RemoveRange(question.Options);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        question.Type = prepared.Type;
        question.Points = prepared.Points;
        question.Text = prepared.Text;
        question.AcceptedAnswersJson = prepared.AcceptedAnswersJson;
        question.IsCaseSensitive = prepared.IsCaseSensitive;
        question.ImageMediaId = prepared.ImageMediaId;
        question.TableJson = prepared.TableJson;
        question.Code = prepared.Code;
        question.Explanation = prepared.Explanation;

        Guid? newCorrectOptionId = null;
        var newOptions = new List<ExamQuestionOption>();
        for (var i = 0; i < prepared.Options.Count; i++)
        {
            var opt = prepared.Options[i];
            var optId = Guid.NewGuid();
            newOptions.Add(new ExamQuestionOption
            {
                Id = optId,
                ExamQuestionId = question.Id,
                DisplayOrder = i + 1,
                Text = opt.Text,
                IsCorrect = opt.IsCorrect
            });

            if (opt.IsCorrect && (prepared.Type == ExamQuestionType.MultipleChoice || prepared.Type == ExamQuestionType.TrueFalse))
            {
                newCorrectOptionId = optId;
            }
        }

        if (newOptions.Count > 0)
        {
            _dbContext.ExamQuestionOptions.AddRange(newOptions);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (newCorrectOptionId.HasValue)
        {
            question.CorrectOptionId = newCorrectOptionId.Value;
        }

        latestVersion.TotalPoints = nextTotalPoints;
        exam.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var updatedQuestion = await LoadAuthorQuestionByIdAsync(question.Id, cancellationToken);
        return new ExamQuestionMutationResult(ExamAuthoringStatus.Succeeded, updatedQuestion);
    }

    public async Task<ExamQuestionDeleteStatus> DeleteQuestionAsync(
        Guid examId,
        Guid questionId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.Exams
            .FirstOrDefaultAsync(item => item.Id == examId && item.DeletedAtUtc == null, cancellationToken);

        if (exam is null)
        {
            return ExamQuestionDeleteStatus.NotFound;
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return ExamQuestionDeleteStatus.Forbidden;
        }

        var latestVersion = await _dbContext.ExamVersions
            .Where(version => version.ExamId == exam.Id)
            .OrderByDescending(version => version.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestVersion is null)
        {
            return ExamQuestionDeleteStatus.NotFound;
        }

        var questions = await _dbContext.ExamQuestions
            .Include(q => q.Options)
            .Where(q => q.ExamVersionId == latestVersion.Id)
            .OrderBy(q => q.DisplayOrder)
            .ToListAsync(cancellationToken);

        var target = questions.FirstOrDefault(q => q.Id == questionId);
        if (target is null)
        {
            return ExamQuestionDeleteStatus.NotFound;
        }

        if (await _dbContext.ExamAttempts.AsNoTracking().AnyAsync(a => a.ExamVersionId == latestVersion.Id, cancellationToken))
        {
            return ExamQuestionDeleteStatus.Conflict;
        }

        if (exam.Status == ExamStatus.Published && questions.Count <= 1)
        {
            return ExamQuestionDeleteStatus.Conflict;
        }

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        target.CorrectOptionId = null;
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (target.Options.Count > 0)
        {
            _dbContext.ExamQuestionOptions.RemoveRange(target.Options);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        _dbContext.ExamQuestions.Remove(target);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var remaining = questions.Where(q => q.Id != target.Id).OrderBy(q => q.DisplayOrder).ToList();
        for (var i = 0; i < remaining.Count; i++)
        {
            remaining[i].DisplayOrder = i + 1;
        }

        var nextTotalPoints = remaining.Sum(q => q.Points);
        latestVersion.TotalPoints = nextTotalPoints;
        if (latestVersion.PassingScore.HasValue && latestVersion.PassingScore.Value > nextTotalPoints)
        {
            latestVersion.PassingScore = nextTotalPoints;
        }

        exam.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return ExamQuestionDeleteStatus.Succeeded;
    }

    public async Task<ExamAuthoringMutationResult> PublishExamAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.Exams
            .FirstOrDefaultAsync(item => item.Id == examId && item.DeletedAtUtc == null, cancellationToken);

        if (exam is null)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.NotFound, null, "Exam not found.");
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.Forbidden, null, "You do not have permission to publish this exam.");
        }

        var latestVersion = await _dbContext.ExamVersions
            .Include(v => v.Questions)
                .ThenInclude(q => q.Options)
            .Where(v => v.ExamId == exam.Id)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestVersion is null || string.IsNullOrWhiteSpace(latestVersion.Title))
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "Exam title is required before publishing.");
        }

        if (latestVersion.Questions.Count == 0)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "An exam must have at least one question before publishing.");
        }

        if (exam.StartsAtUtc.HasValue && exam.EndsAtUtc.HasValue && exam.EndsAtUtc.Value <= exam.StartsAtUtc.Value)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "Exam end time must be after start time.");
        }

        foreach (var q in latestVersion.Questions)
        {
            if (string.IsNullOrWhiteSpace(q.Text) || q.Points <= 0)
            {
                return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "Every question must have text and positive points.");
            }

            if (q.Type == ExamQuestionType.ShortAnswer)
            {
                var accepted = DeserializeAcceptedAnswers(q.AcceptedAnswersJson);
                if (accepted.Count == 0)
                {
                    return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "Every short answer question must have at least one accepted answer.");
                }
            }
            else if (q.Type == ExamQuestionType.MultipleSelect)
            {
                if (q.Options.Count < 2 || !q.Options.Any(o => o.IsCorrect))
                {
                    return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "Multiple select questions must have at least two options and one correct answer.");
                }
            }
            else
            {
                if (q.Options.Count < 2 || !q.CorrectOptionId.HasValue)
                {
                    return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, "Choice questions must have at least two options and a correct answer.");
                }
            }
        }

        var totalPoints = latestVersion.Questions.Sum(q => q.Points);
        if (latestVersion.PassingScore.HasValue && latestVersion.PassingScore.Value > totalPoints)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.InvalidInput, null, $"PassingScore cannot exceed total points ({totalPoints}).");
        }

        var nowUtc = DateTime.UtcNow;
        latestVersion.TotalPoints = totalPoints;
        exam.Status = ExamStatus.Published;
        exam.PublishedAtUtc ??= nowUtc;
        exam.UpdatedAtUtc = nowUtc;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var detail = await LoadAuthorExamDetailAsync(exam.Id, cancellationToken);
        return new ExamAuthoringMutationResult(ExamAuthoringStatus.Succeeded, detail);
    }

    public async Task<ExamAuthoringMutationResult> UnpublishExamAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.Exams
            .FirstOrDefaultAsync(item => item.Id == examId && item.DeletedAtUtc == null, cancellationToken);

        if (exam is null)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.NotFound, null, "Exam not found.");
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return new ExamAuthoringMutationResult(ExamAuthoringStatus.Forbidden, null, "You do not have permission to unpublish this exam.");
        }

        exam.Status = ExamStatus.Draft;
        exam.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var detail = await LoadAuthorExamDetailAsync(exam.Id, cancellationToken);
        return new ExamAuthoringMutationResult(ExamAuthoringStatus.Succeeded, detail);
    }

    public async Task<ExamAttemptsOverviewResult> GetExamAttemptsForAuthorAsync(
        Guid examId,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.Exams
            .AsNoTracking()
            .Where(item => item.Id == examId && item.DeletedAtUtc == null)
            .Select(item => new
            {
                item.Id,
                item.AuthorId,
                Status = item.Status.ToString(),
                LatestVersion = item.Versions
                    .OrderByDescending(v => v.VersionNumber)
                    .Select(v => new
                    {
                        v.Id,
                        v.Title,
                        v.TotalPoints,
                        v.PassingScore,
                        Questions = v.Questions
                            .OrderBy(q => q.DisplayOrder)
                            .Select(q => new
                            {
                                q.Id,
                                q.DisplayOrder,
                                q.Text,
                                Type = q.Type.ToString(),
                                q.Points
                            })
                            .ToList()
                    })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (exam?.LatestVersion is null)
        {
            return new ExamAttemptsOverviewResult(ExamAuthoringStatus.NotFound, null, "Exam not found.");
        }

        if (!isAdmin && exam.AuthorId != actorUserId)
        {
            return new ExamAttemptsOverviewResult(
                ExamAuthoringStatus.Forbidden,
                null,
                "You do not have permission to view attempts for this exam.");
        }

        var nowUtc = DateTime.UtcNow;
        var attempts = await _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(a => a.ExamId == examId)
            .OrderByDescending(a => a.StartedAtUtc)
            .Select(a => new
            {
                a.Id,
                a.ExamId,
                a.ExamVersionId,
                a.ExamVersion.VersionNumber,
                ExamTitle = a.ExamVersion.Title,
                StudentId = a.UserId,
                StudentUserName = a.User.UserName ?? string.Empty,
                StudentDisplayName = a.User.DisplayName,
                a.StartedAtUtc,
                a.ExamVersion.DurationMinutes,
                a.SubmittedAtUtc,
                a.Score,
                a.MaxScore,
                a.PassingScore,
                a.TotalQuestions
            })
            .ToListAsync(cancellationToken);

        var attemptItems = attempts.Select(a =>
        {
            var expiresAtUtc = a.StartedAtUtc.AddMinutes(a.DurationMinutes);
            var isSubmitted = a.SubmittedAtUtc.HasValue;
            var maxScore = a.MaxScore > 0 ? a.MaxScore : Math.Max(1, a.TotalQuestions);
            var percentage = a.Score.HasValue ? CalculatePercentage(a.Score.Value, maxScore) : (decimal?)null;
            var passed = a.Score.HasValue && a.PassingScore.HasValue ? a.Score.Value >= a.PassingScore.Value : (bool?)null;

            return new ExamAuthorAttemptItemResponse
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.ExamTitle,
                ExamVersionId = a.ExamVersionId,
                VersionNumber = a.VersionNumber,
                StudentId = a.StudentId,
                StudentUserName = a.StudentUserName,
                StudentDisplayName = a.StudentDisplayName,
                StartedAtUtc = a.StartedAtUtc,
                ExpiresAtUtc = expiresAtUtc,
                SubmittedAtUtc = a.SubmittedAtUtc,
                IsSubmitted = isSubmitted,
                IsExpired = !isSubmitted && nowUtc > expiresAtUtc,
                Score = a.Score,
                MaxScore = maxScore,
                PassingScore = a.PassingScore,
                TotalQuestions = a.TotalQuestions,
                Percentage = percentage,
                Passed = passed
            };
        }).ToList();

        var submitted = attemptItems.Where(a => a.IsSubmitted && a.Score.HasValue).ToList();
        var averageScore = submitted.Count > 0
            ? Math.Round(submitted.Average(a => (decimal)a.Score!.Value), 2)
            : 0m;
        var averagePercentage = submitted.Count > 0
            ? Math.Round(submitted.Average(a => a.Percentage ?? 0m), 2)
            : 0m;

        var passCandidates = submitted.Where(a => a.Passed.HasValue).ToList();
        var passRate = passCandidates.Count > 0
            ? Math.Round((decimal)passCandidates.Count(a => a.Passed == true) * 100m / passCandidates.Count, 2)
            : (decimal?)null;

        var latestQuestionIds = exam.LatestVersion.Questions.Select(q => q.Id).ToList();
        var answerCounts = latestQuestionIds.Count == 0
            ? []
            : await _dbContext.ExamAnswers
                .AsNoTracking()
                .Where(ans => latestQuestionIds.Contains(ans.ExamQuestionId) && ans.ExamAttempt.SubmittedAtUtc != null)
                .GroupBy(ans => ans.ExamQuestionId)
                .Select(g => new
                {
                    QuestionId = g.Key,
                    AnsweredCount = g.Count(),
                    CorrectCount = g.Count(ans => ans.IsCorrect)
                })
                .ToListAsync(cancellationToken);

        var statsByQuestionId = answerCounts.ToDictionary(x => x.QuestionId);
        var questionStats = exam.LatestVersion.Questions.Select(q =>
        {
            statsByQuestionId.TryGetValue(q.Id, out var stat);
            var answered = stat?.AnsweredCount ?? 0;
            var correct = stat?.CorrectCount ?? 0;
            var rate = answered > 0 ? Math.Round((decimal)correct * 100m / answered, 2) : 0m;

            return new ExamQuestionStatisticResponse
            {
                QuestionId = q.Id,
                DisplayOrder = q.DisplayOrder,
                Text = q.Text,
                Type = q.Type,
                Points = q.Points,
                AnsweredCount = answered,
                CorrectCount = correct,
                CorrectRate = rate
            };
        }).ToList();

        var totalPoints = exam.LatestVersion.TotalPoints > 0
            ? exam.LatestVersion.TotalPoints
            : exam.LatestVersion.Questions.Sum(q => q.Points);

        var overview = new ExamAttemptsOverviewResponse
        {
            ExamId = exam.Id,
            Title = exam.LatestVersion.Title,
            Status = exam.Status,
            TotalPoints = totalPoints,
            PassingScore = exam.LatestVersion.PassingScore,
            TotalAttempts = attemptItems.Count,
            SubmittedAttempts = submitted.Count,
            InProgressAttempts = attemptItems.Count(a => !a.IsSubmitted && !a.IsExpired),
            AverageScore = averageScore,
            AveragePercentage = averagePercentage,
            PassRate = passRate,
            QuestionStats = questionStats,
            Attempts = attemptItems
        };

        return new ExamAttemptsOverviewResult(ExamAuthoringStatus.Succeeded, overview);
    }

    public async Task<IReadOnlyList<ExamAuthorAttemptItemResponse>> GetAllAttemptsForAdminAsync(
        Guid? examId = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var query = _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(a => a.Exam.DeletedAtUtc == null);

        if (examId.HasValue)
        {
            query = query.Where(a => a.ExamId == examId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(a =>
                a.ExamVersion.Title.Contains(term)
                || (a.User.UserName != null && a.User.UserName.Contains(term))
                || a.User.DisplayName.Contains(term));
        }

        var rows = await query
            .OrderByDescending(a => a.StartedAtUtc)
            .Take(200)
            .Select(a => new
            {
                a.Id,
                a.ExamId,
                a.ExamVersionId,
                a.ExamVersion.VersionNumber,
                ExamTitle = a.ExamVersion.Title,
                StudentId = a.UserId,
                StudentUserName = a.User.UserName ?? string.Empty,
                StudentDisplayName = a.User.DisplayName,
                a.StartedAtUtc,
                a.ExamVersion.DurationMinutes,
                a.SubmittedAtUtc,
                a.Score,
                a.MaxScore,
                a.PassingScore,
                a.TotalQuestions
            })
            .ToListAsync(cancellationToken);

        return rows.Select(a =>
        {
            var expiresAtUtc = a.StartedAtUtc.AddMinutes(a.DurationMinutes);
            var isSubmitted = a.SubmittedAtUtc.HasValue;
            var maxScore = a.MaxScore > 0 ? a.MaxScore : Math.Max(1, a.TotalQuestions);
            var percentage = a.Score.HasValue ? CalculatePercentage(a.Score.Value, maxScore) : (decimal?)null;
            var passed = a.Score.HasValue && a.PassingScore.HasValue ? a.Score.Value >= a.PassingScore.Value : (bool?)null;

            return new ExamAuthorAttemptItemResponse
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.ExamTitle,
                ExamVersionId = a.ExamVersionId,
                VersionNumber = a.VersionNumber,
                StudentId = a.StudentId,
                StudentUserName = a.StudentUserName,
                StudentDisplayName = a.StudentDisplayName,
                StartedAtUtc = a.StartedAtUtc,
                ExpiresAtUtc = expiresAtUtc,
                SubmittedAtUtc = a.SubmittedAtUtc,
                IsSubmitted = isSubmitted,
                IsExpired = !isSubmitted && nowUtc > expiresAtUtc,
                Score = a.Score,
                MaxScore = maxScore,
                PassingScore = a.PassingScore,
                TotalQuestions = a.TotalQuestions,
                Percentage = percentage,
                Passed = passed
            };
        }).ToList();
    }

    public async Task<ExamAttemptDetailResponse?> StartAttemptAsync(
        Guid userId,
        Guid examId,
        CancellationToken cancellationToken = default)
    {
        var result = await StartExamAttemptAsync(userId, examId, cancellationToken);
        return result.Status == ExamStartStatus.Succeeded ? result.Attempt : null;
    }

    public async Task<ExamStartResult> StartExamAttemptAsync(
        Guid userId,
        Guid examId,
        CancellationToken cancellationToken = default)
    {
        var examData = await _dbContext.Exams
            .AsNoTracking()
            .Where(AvailableExamFilter)
            .Where(exam => exam.Id == examId)
            .Select(exam => new
            {
                exam.Id,
                exam.MaxAttempts,
                exam.StartsAtUtc,
                exam.EndsAtUtc,
                exam.ShowResultsImmediately,
                exam.ShowCorrectAnswers,
                LatestVersion = exam.Versions
                    .Where(version => version.Questions.Any())
                    .OrderByDescending(version => version.VersionNumber)
                    .Select(version => new
                    {
                        version.Id,
                        version.ExamId,
                        version.VersionNumber,
                        version.Title,
                        version.Description,
                        version.DurationMinutes,
                        version.TotalPoints,
                        version.PassingScore,
                        QuestionCount = version.Questions.Count(),
                        ComputedTotalPoints = version.Questions.Sum(q => q.Points)
                    })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (examData?.LatestVersion is null || examData.LatestVersion.QuestionCount <= 0)
        {
            return new ExamStartResult(ExamStartStatus.NotFound, null, "Exam not found.");
        }

        var nowUtc = DateTime.UtcNow;
        if (examData.StartsAtUtc.HasValue && nowUtc < examData.StartsAtUtc.Value)
        {
            return new ExamStartResult(ExamStartStatus.NotStartedYet, null, "This exam has not started yet.");
        }

        if (examData.EndsAtUtc.HasValue && nowUtc > examData.EndsAtUtc.Value)
        {
            return new ExamStartResult(ExamStartStatus.ScheduleEnded, null, "The exam availability window has ended.");
        }

        if (examData.MaxAttempts.HasValue)
        {
            var userAttemptCount = await _dbContext.ExamAttempts
                .AsNoTracking()
                .CountAsync(a => a.ExamId == examData.Id && a.UserId == userId, cancellationToken);

            if (userAttemptCount >= examData.MaxAttempts.Value)
            {
                return new ExamStartResult(
                    ExamStartStatus.MaxAttemptsReached,
                    null,
                    "You have reached the maximum number of attempts allowed for this exam.");
            }
        }

        var latestVersion = examData.LatestVersion;
        var maxScore = latestVersion.TotalPoints > 0
            ? latestVersion.TotalPoints
            : Math.Max(1, latestVersion.ComputedTotalPoints);

        var attempt = new ExamAttempt
        {
            Id = Guid.NewGuid(),
            ExamId = latestVersion.ExamId,
            ExamVersionId = latestVersion.Id,
            UserId = userId,
            StartedAtUtc = nowUtc,
            MaxScore = maxScore,
            PassingScore = latestVersion.PassingScore,
            TotalQuestions = latestVersion.QuestionCount
        };

        _dbContext.ExamAttempts.Add(attempt);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var questions = await QueryQuestionsForVersionAsync(latestVersion.Id, cancellationToken);
        var expiresAtUtc = nowUtc.AddMinutes(latestVersion.DurationMinutes);

        return new ExamStartResult(
            ExamStartStatus.Succeeded,
            new ExamAttemptDetailResponse
            {
                AttemptId = attempt.Id,
                ExamId = attempt.ExamId,
                ExamVersionId = attempt.ExamVersionId,
                VersionNumber = latestVersion.VersionNumber,
                Title = latestVersion.Title,
                Description = latestVersion.Description,
                DurationMinutes = latestVersion.DurationMinutes,
                StartedAtUtc = nowUtc,
                ExpiresAtUtc = expiresAtUtc,
                SubmittedAtUtc = null,
                IsSubmitted = false,
                IsExpired = false,
                Score = null,
                MaxScore = maxScore,
                PassingScore = latestVersion.PassingScore,
                ShowResultsImmediately = examData.ShowResultsImmediately,
                ShowCorrectAnswers = examData.ShowCorrectAnswers,
                TotalQuestions = attempt.TotalQuestions,
                Questions = questions
            });
    }

    public async Task<IReadOnlyList<MyExamAttemptResponse>> GetMyAttemptsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;

        var rows = await _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(attempt => attempt.UserId == userId)
            .OrderByDescending(attempt => attempt.StartedAtUtc)
            .Select(attempt => new
            {
                attempt.Id,
                attempt.ExamId,
                attempt.ExamVersionId,
                attempt.ExamVersion.VersionNumber,
                attempt.ExamVersion.Title,
                attempt.Exam.CommunityId,
                attempt.Exam.BranchId,
                attempt.Exam.AuthorId,
                attempt.Exam.ShowResultsImmediately,
                attempt.Exam.EndsAtUtc,
                attempt.ExamVersion.DurationMinutes,
                attempt.StartedAtUtc,
                attempt.SubmittedAtUtc,
                attempt.Score,
                attempt.MaxScore,
                attempt.PassingScore,
                attempt.TotalQuestions
            })
            .ToListAsync(cancellationToken);

        return rows.Select(row =>
        {
            var expiresAtUtc = row.StartedAtUtc.AddMinutes(row.DurationMinutes);
            var isSubmitted = row.SubmittedAtUtc.HasValue;
            var maxScore = row.MaxScore > 0 ? row.MaxScore : Math.Max(1, row.TotalQuestions);
            var resultsVisible = row.AuthorId == userId
                || row.ShowResultsImmediately
                || (row.EndsAtUtc.HasValue && nowUtc >= row.EndsAtUtc.Value);

            int? visibleScore = resultsVisible ? row.Score : null;
            decimal? percentage = visibleScore.HasValue ? CalculatePercentage(visibleScore.Value, maxScore) : null;
            bool? passed = visibleScore.HasValue && row.PassingScore.HasValue
                ? visibleScore.Value >= row.PassingScore.Value
                : null;

            return new MyExamAttemptResponse
            {
                AttemptId = row.Id,
                ExamId = row.ExamId,
                ExamVersionId = row.ExamVersionId,
                VersionNumber = row.VersionNumber,
                Title = row.Title,
                CommunityId = row.CommunityId,
                BranchId = row.BranchId,
                DurationMinutes = row.DurationMinutes,
                StartedAtUtc = row.StartedAtUtc,
                ExpiresAtUtc = expiresAtUtc,
                SubmittedAtUtc = row.SubmittedAtUtc,
                IsSubmitted = isSubmitted,
                IsExpired = !isSubmitted && nowUtc > expiresAtUtc,
                Score = visibleScore,
                MaxScore = maxScore,
                PassingScore = resultsVisible ? row.PassingScore : null,
                Passed = passed,
                ResultsVisible = resultsVisible,
                TotalQuestions = row.TotalQuestions,
                Percentage = percentage
            };
        }).ToList();
    }

    public Task<ExamAttemptReadResult> GetAttemptByIdAsync(
        Guid userId,
        Guid attemptId,
        CancellationToken cancellationToken = default)
        => GetAttemptByIdAsync(userId, attemptId, false, cancellationToken);

    public async Task<ExamAttemptReadResult> GetAttemptByIdAsync(
        Guid userId,
        Guid attemptId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var attempt = await _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(item => item.Id == attemptId)
            .Select(item => new
            {
                item.Id,
                item.UserId,
                ExamAuthorId = item.Exam.AuthorId,
                item.Exam.ShowResultsImmediately,
                item.Exam.ShowCorrectAnswers,
                item.Exam.EndsAtUtc,
                item.ExamId,
                item.ExamVersionId,
                item.ExamVersion.VersionNumber,
                item.ExamVersion.Title,
                item.ExamVersion.Description,
                item.ExamVersion.DurationMinutes,
                item.StartedAtUtc,
                item.SubmittedAtUtc,
                item.Score,
                item.MaxScore,
                item.PassingScore,
                item.TotalQuestions
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (attempt is null)
        {
            return new ExamAttemptReadResult(ExamAttemptAccessStatus.NotFound, null);
        }

        var isAuthorOrAdmin = isAdmin || attempt.ExamAuthorId == userId;
        if (attempt.UserId != userId && !isAuthorOrAdmin)
        {
            return new ExamAttemptReadResult(ExamAttemptAccessStatus.Forbidden, null);
        }

        var nowUtc = DateTime.UtcNow;
        var questions = await QueryQuestionsForVersionAsync(attempt.ExamVersionId, cancellationToken);
        var expiresAtUtc = attempt.StartedAtUtc.AddMinutes(attempt.DurationMinutes);
        var isSubmitted = attempt.SubmittedAtUtc.HasValue;
        var maxScore = attempt.MaxScore > 0 ? attempt.MaxScore : Math.Max(1, attempt.TotalQuestions);
        var resultsVisible = isAuthorOrAdmin
            || attempt.ShowResultsImmediately
            || (attempt.EndsAtUtc.HasValue && nowUtc >= attempt.EndsAtUtc.Value);

        return new ExamAttemptReadResult(
            ExamAttemptAccessStatus.Succeeded,
            new ExamAttemptDetailResponse
            {
                AttemptId = attempt.Id,
                ExamId = attempt.ExamId,
                ExamVersionId = attempt.ExamVersionId,
                VersionNumber = attempt.VersionNumber,
                Title = attempt.Title,
                Description = attempt.Description,
                DurationMinutes = attempt.DurationMinutes,
                StartedAtUtc = attempt.StartedAtUtc,
                ExpiresAtUtc = expiresAtUtc,
                SubmittedAtUtc = attempt.SubmittedAtUtc,
                IsSubmitted = isSubmitted,
                IsExpired = !isSubmitted && nowUtc > expiresAtUtc,
                Score = resultsVisible ? attempt.Score : null,
                MaxScore = maxScore,
                PassingScore = resultsVisible ? attempt.PassingScore : null,
                ShowResultsImmediately = attempt.ShowResultsImmediately,
                ShowCorrectAnswers = attempt.ShowCorrectAnswers,
                TotalQuestions = attempt.TotalQuestions,
                Questions = questions
            });
    }

    public async Task<ExamSubmitResult> SubmitAttemptAsync(
        Guid userId,
        Guid attemptId,
        SubmitExamAttemptRequest request,
        CancellationToken cancellationToken = default)
    {
        var attempt = await _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(item => item.Id == attemptId)
            .Select(item => new
            {
                item.Id,
                item.UserId,
                ExamAuthorId = item.Exam.AuthorId,
                item.Exam.ShowResultsImmediately,
                item.Exam.ShowCorrectAnswers,
                item.Exam.EndsAtUtc,
                item.ExamId,
                item.ExamVersionId,
                item.StartedAtUtc,
                item.SubmittedAtUtc,
                item.MaxScore,
                item.PassingScore,
                item.TotalQuestions,
                item.ExamVersion.VersionNumber,
                item.ExamVersion.Title,
                item.ExamVersion.Description,
                item.ExamVersion.DurationMinutes
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (attempt is null)
        {
            return new ExamSubmitResult(ExamSubmitStatus.NotFound, null);
        }

        if (attempt.UserId != userId)
        {
            return new ExamSubmitResult(ExamSubmitStatus.Forbidden, null);
        }

        if (attempt.SubmittedAtUtc.HasValue)
        {
            return new ExamSubmitResult(
                ExamSubmitStatus.AlreadySubmitted,
                null,
                "This exam attempt has already been submitted.");
        }

        var nowUtc = DateTime.UtcNow;
        var expiresAtUtc = attempt.StartedAtUtc.AddMinutes(attempt.DurationMinutes);
        if (nowUtc > expiresAtUtc)
        {
            return new ExamSubmitResult(
                ExamSubmitStatus.Expired,
                null,
                "The exam attempt time limit has expired.");
        }

        if (request is null)
        {
            return new ExamSubmitResult(
                ExamSubmitStatus.InvalidSubmission,
                null,
                "Submission payload is required.");
        }

        var submittedAnswers = request.Answers ?? [];
        var seenQuestionIds = new HashSet<Guid>();
        foreach (var item in submittedAnswers)
        {
            if (item is null)
            {
                return new ExamSubmitResult(
                    ExamSubmitStatus.InvalidSubmission,
                    null,
                    "Answer items cannot be null.");
            }

            if (item.QuestionId == Guid.Empty)
            {
                return new ExamSubmitResult(
                    ExamSubmitStatus.InvalidSubmission,
                    null,
                    "QuestionId cannot be empty.");
            }

            if (!seenQuestionIds.Add(item.QuestionId))
            {
                return new ExamSubmitResult(
                    ExamSubmitStatus.InvalidSubmission,
                    null,
                    "Duplicate answers for the same question are not allowed.");
            }
        }

        var versionQuestions = await QueryVersionQuestionDataAsync(attempt.ExamVersionId, cancellationToken);
        var questionsById = versionQuestions.ToDictionary(question => question.Id);
        var maxScore = attempt.MaxScore > 0 ? attempt.MaxScore : Math.Max(1, versionQuestions.Sum(q => q.Points));

        var answerEntities = new List<ExamAnswer>(submittedAnswers.Count);
        var score = 0;

        foreach (var submitted in submittedAnswers)
        {
            if (!questionsById.TryGetValue(submitted.QuestionId, out var question))
            {
                return new ExamSubmitResult(
                    ExamSubmitStatus.InvalidSubmission,
                    null,
                    "One or more questions do not belong to this exam version.");
            }

            var graded = GradeSubmittedAnswer(question, submitted);
            if (!graded.IsValid)
            {
                return new ExamSubmitResult(
                    ExamSubmitStatus.InvalidSubmission,
                    null,
                    graded.ErrorMessage);
            }

            score += graded.EarnedPoints;

            answerEntities.Add(new ExamAnswer
            {
                Id = Guid.NewGuid(),
                ExamAttemptId = attempt.Id,
                ExamVersionId = attempt.ExamVersionId,
                ExamQuestionId = question.Id,
                SelectedOptionId = graded.SelectedOptionId,
                SelectedOptionIdsJson = graded.SelectedOptionIdsJson,
                TextAnswer = graded.TextAnswer,
                IsCorrect = graded.IsCorrect,
                EarnedPoints = graded.EarnedPoints,
                AnsweredAtUtc = nowUtc
            });
        }

        await using var transaction = _dbContext.Database.IsRelational()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var updatedRows = await _dbContext.ExamAttempts
            .Where(item => item.Id == attempt.Id
                && item.UserId == userId
                && item.SubmittedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.SubmittedAtUtc, (DateTime?)nowUtc)
                    .SetProperty(item => item.Score, (int?)score)
                    .SetProperty(item => item.MaxScore, maxScore),
                cancellationToken);

        if (updatedRows == 0)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            return new ExamSubmitResult(
                ExamSubmitStatus.AlreadySubmitted,
                null,
                "This exam attempt has already been submitted.");
        }

        if (answerEntities.Count > 0)
        {
            _dbContext.ExamAnswers.AddRange(answerEntities);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                var alreadySubmitted = await _dbContext.ExamAttempts
                    .AsNoTracking()
                    .AnyAsync(item => item.Id == attemptId && item.SubmittedAtUtc != null, cancellationToken);

                if (alreadySubmitted)
                {
                    return new ExamSubmitResult(
                        ExamSubmitStatus.AlreadySubmitted,
                        null,
                        "This exam attempt has already been submitted.");
                }

                throw;
            }
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var resultsVisible = attempt.ExamAuthorId == userId
            || attempt.ShowResultsImmediately
            || (attempt.EndsAtUtc.HasValue && nowUtc >= attempt.EndsAtUtc.Value);
        var correctAnswersVisible = resultsVisible && (attempt.ExamAuthorId == userId || attempt.ShowCorrectAnswers);

        var answersByQuestionId = answerEntities.ToDictionary(answer => answer.ExamQuestionId);
        var resultDto = BuildResultResponse(
            attempt.Id,
            attempt.ExamId,
            attempt.ExamVersionId,
            attempt.VersionNumber,
            attempt.Title,
            attempt.Description,
            attempt.DurationMinutes,
            attempt.StartedAtUtc,
            nowUtc,
            score,
            maxScore,
            attempt.PassingScore,
            attempt.TotalQuestions,
            resultsVisible,
            correctAnswersVisible,
            versionQuestions,
            answersByQuestionId);

        return new ExamSubmitResult(ExamSubmitStatus.Succeeded, resultDto);
    }

    public Task<ExamResultReadResult> GetAttemptResultAsync(
        Guid userId,
        Guid attemptId,
        CancellationToken cancellationToken = default)
        => GetAttemptResultAsync(userId, attemptId, false, cancellationToken);

    public async Task<ExamResultReadResult> GetAttemptResultAsync(
        Guid userId,
        Guid attemptId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var attempt = await _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(item => item.Id == attemptId)
            .Select(item => new
            {
                item.Id,
                item.UserId,
                ExamAuthorId = item.Exam.AuthorId,
                item.Exam.ShowResultsImmediately,
                item.Exam.ShowCorrectAnswers,
                item.Exam.EndsAtUtc,
                item.ExamId,
                item.ExamVersionId,
                item.ExamVersion.VersionNumber,
                item.ExamVersion.Title,
                item.ExamVersion.Description,
                item.ExamVersion.DurationMinutes,
                item.StartedAtUtc,
                item.SubmittedAtUtc,
                item.Score,
                item.MaxScore,
                item.PassingScore,
                item.TotalQuestions
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (attempt is null)
        {
            return new ExamResultReadResult(ExamResultReadStatus.NotFound, null);
        }

        var isAuthorOrAdmin = isAdmin || attempt.ExamAuthorId == userId;
        if (attempt.UserId != userId && !isAuthorOrAdmin)
        {
            return new ExamResultReadResult(ExamResultReadStatus.Forbidden, null);
        }

        if (!attempt.SubmittedAtUtc.HasValue || !attempt.Score.HasValue)
        {
            return new ExamResultReadResult(ExamResultReadStatus.NotSubmittedYet, null);
        }

        var nowUtc = DateTime.UtcNow;
        var resultsVisible = isAuthorOrAdmin
            || attempt.ShowResultsImmediately
            || (attempt.EndsAtUtc.HasValue && nowUtc >= attempt.EndsAtUtc.Value);

        if (!resultsVisible)
        {
            return new ExamResultReadResult(
                ExamResultReadStatus.ResultsHidden,
                null,
                "Exam results are hidden until the exam availability window ends.");
        }

        var correctAnswersVisible = isAuthorOrAdmin || attempt.ShowCorrectAnswers;

        var versionQuestions = await QueryVersionQuestionDataAsync(attempt.ExamVersionId, cancellationToken);
        var answers = await _dbContext.ExamAnswers
            .AsNoTracking()
            .Where(answer => answer.ExamAttemptId == attempt.Id)
            .ToListAsync(cancellationToken);

        var maxScore = attempt.MaxScore > 0 ? attempt.MaxScore : Math.Max(1, versionQuestions.Sum(q => q.Points));
        var answersByQuestionId = answers.ToDictionary(answer => answer.ExamQuestionId);
        var resultDto = BuildResultResponse(
            attempt.Id,
            attempt.ExamId,
            attempt.ExamVersionId,
            attempt.VersionNumber,
            attempt.Title,
            attempt.Description,
            attempt.DurationMinutes,
            attempt.StartedAtUtc,
            attempt.SubmittedAtUtc.Value,
            attempt.Score.Value,
            maxScore,
            attempt.PassingScore,
            attempt.TotalQuestions,
            resultsVisible: true,
            correctAnswersVisible: correctAnswersVisible,
            versionQuestions,
            answersByQuestionId);

        return new ExamResultReadResult(ExamResultReadStatus.Succeeded, resultDto);
    }

    private async Task<IReadOnlyList<ExamSummaryResponse>> QueryExamSummariesAsync(
        IQueryable<Exam> query,
        Guid? communityId,
        Guid? branchId,
        ExamStatus? statusFilter,
        string? search,
        CancellationToken cancellationToken)
    {
        if (communityId.HasValue)
        {
            query = query.Where(exam => exam.CommunityId == communityId.Value);
        }

        if (branchId.HasValue)
        {
            query = query.Where(exam => exam.BranchId == branchId.Value);
        }

        if (statusFilter.HasValue)
        {
            query = query.Where(exam => exam.Status == statusFilter.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(exam => exam.Versions
                .OrderByDescending(version => version.VersionNumber)
                .Take(1)
                .Any(version => version.Title.Contains(term) || version.Description.Contains(term)));
        }

        return await query
            .OrderByDescending(exam => exam.CreatedAtUtc)
            .Select(exam => new
            {
                Exam = exam,
                AuthorDisplayName = exam.Author.DisplayName,
                AuthorUserName = exam.Author.UserName ?? string.Empty,
                CommunityNameAr = exam.Community.NameAr,
                CommunityNameEn = exam.Community.NameEn,
                BranchNameAr = exam.Branch != null ? exam.Branch.NameAr : null,
                BranchNameEn = exam.Branch != null ? exam.Branch.NameEn : null,
                CourseTitle = exam.Course != null ? exam.Course.Title : null,
                Status = exam.Status.ToString(),
                AttemptCount = exam.Attempts.Count(),
                LatestVersion = exam.Versions
                    .OrderByDescending(version => version.VersionNumber)
                    .Select(version => new
                    {
                        version.Id,
                        version.VersionNumber,
                        version.Title,
                        version.Description,
                        version.DurationMinutes,
                        version.TotalPoints,
                        version.PassingScore,
                        QuestionCount = version.Questions.Count(),
                        ComputedTotalPoints = version.Questions.Sum(q => q.Points)
                    })
                    .FirstOrDefault()
            })
            .Where(item => item.LatestVersion != null)
            .Select(item => new ExamSummaryResponse
            {
                Id = item.Exam.Id,
                AuthorId = item.Exam.AuthorId,
                AuthorDisplayName = item.AuthorDisplayName,
                AuthorUserName = item.AuthorUserName,
                CommunityId = item.Exam.CommunityId,
                CommunityNameAr = item.CommunityNameAr,
                CommunityNameEn = item.CommunityNameEn,
                BranchId = item.Exam.BranchId,
                BranchNameAr = item.BranchNameAr,
                BranchNameEn = item.BranchNameEn,
                CourseId = item.Exam.CourseId,
                CourseTitle = item.CourseTitle,
                Status = item.Status,
                LatestVersionId = item.LatestVersion!.Id,
                VersionNumber = item.LatestVersion.VersionNumber,
                Title = item.LatestVersion.Title,
                Description = item.LatestVersion.Description,
                DurationMinutes = item.LatestVersion.DurationMinutes,
                TotalPoints = item.LatestVersion.TotalPoints > 0
                    ? item.LatestVersion.TotalPoints
                    : item.LatestVersion.ComputedTotalPoints,
                PassingScore = item.LatestVersion.PassingScore,
                MaxAttempts = item.Exam.MaxAttempts,
                StartsAtUtc = item.Exam.StartsAtUtc,
                EndsAtUtc = item.Exam.EndsAtUtc,
                ShowResultsImmediately = item.Exam.ShowResultsImmediately,
                ShowCorrectAnswers = item.Exam.ShowCorrectAnswers,
                QuestionCount = item.LatestVersion.QuestionCount,
                AttemptCount = item.AttemptCount,
                CreatedAtUtc = item.Exam.CreatedAtUtc,
                UpdatedAtUtc = item.Exam.UpdatedAtUtc,
                PublishedAtUtc = item.Exam.PublishedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<AuthorExamDetailResponse?> LoadAuthorExamDetailAsync(
        Guid examId,
        CancellationToken cancellationToken)
    {
        var exam = await _dbContext.Exams
            .AsNoTracking()
            .Where(item => item.Id == examId && item.DeletedAtUtc == null)
            .Select(item => new
            {
                item.Id,
                item.AuthorId,
                AuthorDisplayName = item.Author.DisplayName,
                AuthorUserName = item.Author.UserName ?? string.Empty,
                item.CommunityId,
                CommunityNameAr = item.Community.NameAr,
                CommunityNameEn = item.Community.NameEn,
                item.BranchId,
                BranchNameAr = item.Branch != null ? item.Branch.NameAr : null,
                BranchNameEn = item.Branch != null ? item.Branch.NameEn : null,
                item.CourseId,
                CourseTitle = item.Course != null ? item.Course.Title : null,
                Status = item.Status.ToString(),
                item.MaxAttempts,
                item.StartsAtUtc,
                item.EndsAtUtc,
                item.ShowResultsImmediately,
                item.ShowCorrectAnswers,
                item.CreatedAtUtc,
                item.UpdatedAtUtc,
                item.PublishedAtUtc,
                AttemptCount = item.Attempts.Count(),
                LatestVersion = item.Versions
                    .OrderByDescending(v => v.VersionNumber)
                    .Select(v => new
                    {
                        v.Id,
                        v.VersionNumber,
                        v.Title,
                        v.Description,
                        v.DurationMinutes,
                        v.TotalPoints,
                        v.PassingScore
                    })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (exam?.LatestVersion is null)
        {
            return null;
        }

        var latestVersionHasAttempts = await _dbContext.ExamAttempts
            .AsNoTracking()
            .AnyAsync(a => a.ExamVersionId == exam.LatestVersion.Id, cancellationToken);

        var rawQuestions = await _dbContext.ExamQuestions
            .AsNoTracking()
            .Where(q => q.ExamVersionId == exam.LatestVersion.Id)
            .OrderBy(q => q.DisplayOrder)
            .Select(q => new
            {
                q.Id,
                q.DisplayOrder,
                Type = q.Type.ToString(),
                q.Points,
                q.Text,
                q.ImageMediaId,
                q.TableJson,
                q.Code,
                q.Explanation,
                q.CorrectOptionId,
                q.AcceptedAnswersJson,
                q.IsCaseSensitive,
                Options = q.Options
                    .OrderBy(o => o.DisplayOrder)
                    .Select(o => new
                    {
                        o.Id,
                        o.DisplayOrder,
                        o.Text,
                        o.IsCorrect
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var questions = rawQuestions.Select(q => new AuthorExamQuestionResponse
        {
            Id = q.Id,
            DisplayOrder = q.DisplayOrder,
            Type = q.Type,
            Points = q.Points,
            Text = q.Text,
            ImageMediaId = q.ImageMediaId,
            TableJson = q.TableJson,
            Code = q.Code,
            Explanation = q.Explanation,
            CorrectOptionId = q.CorrectOptionId,
            AcceptedAnswers = DeserializeAcceptedAnswers(q.AcceptedAnswersJson),
            IsCaseSensitive = q.IsCaseSensitive,
            Options = q.Options
                .Select(o => new AuthorExamQuestionOptionResponse
                {
                    Id = o.Id,
                    DisplayOrder = o.DisplayOrder,
                    Text = o.Text,
                    IsCorrect = o.IsCorrect || (q.CorrectOptionId.HasValue && o.Id == q.CorrectOptionId.Value)
                })
                .ToList()
        }).ToList();

        var totalPoints = exam.LatestVersion.TotalPoints > 0
            ? exam.LatestVersion.TotalPoints
            : questions.Sum(q => q.Points);

        return new AuthorExamDetailResponse
        {
            Id = exam.Id,
            AuthorId = exam.AuthorId,
            AuthorDisplayName = exam.AuthorDisplayName,
            AuthorUserName = exam.AuthorUserName,
            CommunityId = exam.CommunityId,
            CommunityNameAr = exam.CommunityNameAr,
            CommunityNameEn = exam.CommunityNameEn,
            BranchId = exam.BranchId,
            BranchNameAr = exam.BranchNameAr,
            BranchNameEn = exam.BranchNameEn,
            CourseId = exam.CourseId,
            CourseTitle = exam.CourseTitle,
            Status = exam.Status,
            LatestVersionId = exam.LatestVersion.Id,
            VersionNumber = exam.LatestVersion.VersionNumber,
            LatestVersionHasAttempts = latestVersionHasAttempts,
            Title = exam.LatestVersion.Title,
            Description = exam.LatestVersion.Description,
            DurationMinutes = exam.LatestVersion.DurationMinutes,
            TotalPoints = totalPoints,
            PassingScore = exam.LatestVersion.PassingScore,
            MaxAttempts = exam.MaxAttempts,
            StartsAtUtc = exam.StartsAtUtc,
            EndsAtUtc = exam.EndsAtUtc,
            ShowResultsImmediately = exam.ShowResultsImmediately,
            ShowCorrectAnswers = exam.ShowCorrectAnswers,
            QuestionCount = questions.Count,
            AttemptCount = exam.AttemptCount,
            CreatedAtUtc = exam.CreatedAtUtc,
            UpdatedAtUtc = exam.UpdatedAtUtc,
            PublishedAtUtc = exam.PublishedAtUtc,
            Questions = questions
        };
    }

    private async Task<AuthorExamQuestionResponse?> LoadAuthorQuestionByIdAsync(
        Guid questionId,
        CancellationToken cancellationToken)
    {
        var raw = await _dbContext.ExamQuestions
            .AsNoTracking()
            .Where(q => q.Id == questionId)
            .Select(q => new
            {
                q.Id,
                q.DisplayOrder,
                Type = q.Type.ToString(),
                q.Points,
                q.Text,
                q.ImageMediaId,
                q.TableJson,
                q.Code,
                q.Explanation,
                q.CorrectOptionId,
                q.AcceptedAnswersJson,
                q.IsCaseSensitive,
                Options = q.Options
                    .OrderBy(o => o.DisplayOrder)
                    .Select(o => new
                    {
                        o.Id,
                        o.DisplayOrder,
                        o.Text,
                        o.IsCorrect
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return raw is null
            ? null
            : new AuthorExamQuestionResponse
            {
                Id = raw.Id,
                DisplayOrder = raw.DisplayOrder,
                Type = raw.Type,
                Points = raw.Points,
                Text = raw.Text,
                ImageMediaId = raw.ImageMediaId,
                TableJson = raw.TableJson,
                Code = raw.Code,
                Explanation = raw.Explanation,
                CorrectOptionId = raw.CorrectOptionId,
                AcceptedAnswers = DeserializeAcceptedAnswers(raw.AcceptedAnswersJson),
                IsCaseSensitive = raw.IsCaseSensitive,
                Options = raw.Options
                    .Select(o => new AuthorExamQuestionOptionResponse
                    {
                        Id = o.Id,
                        DisplayOrder = o.DisplayOrder,
                        Text = o.Text,
                        IsCorrect = o.IsCorrect || (raw.CorrectOptionId.HasValue && o.Id == raw.CorrectOptionId.Value)
                    })
                    .ToList()
            };
    }

    private async Task<IReadOnlyList<ExamQuestionResponse>> QueryQuestionsForVersionAsync(
        Guid examVersionId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.ExamQuestions
            .AsNoTracking()
            .Where(question => question.ExamVersionId == examVersionId)
            .OrderBy(question => question.DisplayOrder)
            .Select(question => new ExamQuestionResponse
            {
                Id = question.Id,
                DisplayOrder = question.DisplayOrder,
                Type = question.Type.ToString(),
                Points = question.Points,
                IsCaseSensitive = question.IsCaseSensitive,
                Text = question.Text,
                ImageMediaId = question.ImageMediaId,
                TableJson = question.TableJson,
                Code = question.Code,
                Options = question.Options
                    .OrderBy(option => option.DisplayOrder)
                    .Select(option => new ExamQuestionOptionResponse
                    {
                        Id = option.Id,
                        DisplayOrder = option.DisplayOrder,
                        Text = option.Text
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<List<VersionQuestionData>> QueryVersionQuestionDataAsync(
        Guid examVersionId,
        CancellationToken cancellationToken)
    {
        var raw = await _dbContext.ExamQuestions
            .AsNoTracking()
            .Where(question => question.ExamVersionId == examVersionId)
            .OrderBy(question => question.DisplayOrder)
            .Select(question => new
            {
                question.Id,
                question.DisplayOrder,
                question.Type,
                question.Points,
                question.Text,
                question.ImageMediaId,
                question.TableJson,
                question.Code,
                question.CorrectOptionId,
                question.AcceptedAnswersJson,
                question.IsCaseSensitive,
                question.Explanation,
                Options = question.Options
                    .OrderBy(option => option.DisplayOrder)
                    .Select(option => new
                    {
                        option.Id,
                        option.DisplayOrder,
                        option.Text,
                        option.IsCorrect
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return raw.Select(q =>
        {
            var correctIds = q.Options
                .Where(o => o.IsCorrect || (q.CorrectOptionId.HasValue && o.Id == q.CorrectOptionId.Value))
                .Select(o => o.Id)
                .ToHashSet();

            return new VersionQuestionData
            {
                Id = q.Id,
                DisplayOrder = q.DisplayOrder,
                Type = q.Type,
                Points = q.Points > 0 ? q.Points : 1,
                Text = q.Text,
                ImageMediaId = q.ImageMediaId,
                TableJson = q.TableJson,
                Code = q.Code,
                CorrectOptionId = q.CorrectOptionId,
                CorrectOptionIds = correctIds,
                AcceptedAnswers = DeserializeAcceptedAnswers(q.AcceptedAnswersJson),
                IsCaseSensitive = q.IsCaseSensitive,
                Explanation = q.Explanation,
                Options = q.Options
                    .Select(o => new ExamQuestionOptionResponse
                    {
                        Id = o.Id,
                        DisplayOrder = o.DisplayOrder,
                        Text = o.Text
                    })
                    .ToList()
            };
        }).ToList();
    }

    private async Task<ExamSettingsValidation> ValidateExamSettingsAsync(
        SaveExamRequest request,
        bool isCreate,
        CancellationToken cancellationToken)
    {
        var title = (request.Title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > MaxTitleLength)
        {
            return ExamSettingsValidation.Invalid($"Title must be between 1 and {MaxTitleLength} characters.");
        }

        var description = (request.Description ?? string.Empty).Trim();
        if (description.Length > MaxDescriptionLength)
        {
            return ExamSettingsValidation.Invalid($"Description must be {MaxDescriptionLength} characters or fewer.");
        }

        if (request.DurationMinutes < MinDurationMinutes || request.DurationMinutes > MaxDurationMinutes)
        {
            return ExamSettingsValidation.Invalid(
                $"DurationMinutes must be between {MinDurationMinutes} and {MaxDurationMinutes}.");
        }

        if (request.PassingScore.HasValue && request.PassingScore.Value < 0)
        {
            return ExamSettingsValidation.Invalid("PassingScore cannot be negative.");
        }

        if (request.MaxAttempts.HasValue && request.MaxAttempts.Value < 1)
        {
            return ExamSettingsValidation.Invalid("MaxAttempts must be at least 1.");
        }

        DateTime? startsAtUtc = request.StartsAtUtc?.ToUniversalTime();
        DateTime? endsAtUtc = request.EndsAtUtc?.ToUniversalTime();
        if (startsAtUtc.HasValue && endsAtUtc.HasValue && endsAtUtc.Value <= startsAtUtc.Value)
        {
            return ExamSettingsValidation.Invalid("EndsAtUtc must be after StartsAtUtc.");
        }

        ExamStatus? requestedStatus = null;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            requestedStatus = ParseStatusFilter(request.Status);
            if (requestedStatus is null)
            {
                return ExamSettingsValidation.Invalid("Status must be either 'Draft' or 'Published'.");
            }
        }
        else if (isCreate)
        {
            requestedStatus = ExamStatus.Draft;
        }

        if (request.CommunityId == Guid.Empty)
        {
            return ExamSettingsValidation.Invalid("CommunityId is required.");
        }

        var communityExists = await _dbContext.Communities
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.CommunityId && c.IsActive, cancellationToken);

        if (!communityExists)
        {
            return ExamSettingsValidation.Invalid("Selected community was not found or is inactive.");
        }

        if (request.BranchId.HasValue)
        {
            if (request.BranchId.Value == Guid.Empty)
            {
                return ExamSettingsValidation.Invalid("Invalid BranchId.");
            }

            var branchValid = await _dbContext.Branches
                .AsNoTracking()
                .AnyAsync(
                    b => b.Id == request.BranchId.Value && b.CommunityId == request.CommunityId && b.IsActive,
                    cancellationToken);

            if (!branchValid)
            {
                return ExamSettingsValidation.Invalid("Selected branch was not found in this community or is inactive.");
            }
        }

        if (request.CourseId.HasValue)
        {
            if (request.CourseId.Value == Guid.Empty)
            {
                return ExamSettingsValidation.Invalid("Invalid CourseId.");
            }

            var courseValid = await _dbContext.Courses
                .AsNoTracking()
                .AnyAsync(
                    c => c.Id == request.CourseId.Value
                        && c.DeletedAtUtc == null
                        && c.Community.IsActive
                        && c.CommunityId == request.CommunityId,
                    cancellationToken);

            if (!courseValid)
            {
                return ExamSettingsValidation.Invalid("Selected course was not found in this community.");
            }
        }

        return new ExamSettingsValidation(
            true,
            null,
            title,
            description,
            request.PassingScore,
            startsAtUtc,
            endsAtUtc,
            requestedStatus);
    }

    private async Task<(bool IsValid, string? ErrorMessage, List<PreparedQuestion> Questions)> ValidateAndPrepareQuestionsAsync(
        IReadOnlyList<SaveExamQuestionRequest> requests,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        if (requests.Count > MaxQuestionsPerExam)
        {
            return (false, $"An exam cannot contain more than {MaxQuestionsPerExam} questions.", []);
        }

        var prepared = new List<PreparedQuestion>(requests.Count);
        for (var i = 0; i < requests.Count; i++)
        {
            var result = await ValidateAndPrepareSingleQuestionAsync(
                requests[i],
                i + 1,
                actorUserId,
                isAdmin,
                cancellationToken);
            if (!result.IsValid)
            {
                return (false, $"Question {i + 1}: {result.ErrorMessage}", []);
            }

            prepared.Add(result.Question!);
        }

        return (true, null, prepared);
    }

    private async Task<(bool IsValid, string? ErrorMessage, PreparedQuestion? Question)> ValidateAndPrepareSingleQuestionAsync(
        SaveExamQuestionRequest request,
        int displayOrder,
        Guid actorUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return (false, "Question item cannot be null.", null);
        }

        if (!TryParseQuestionType(request.Type, out var questionType))
        {
            return (false, "Question type must be MultipleChoice, MultipleSelect, TrueFalse, or ShortAnswer.", null);
        }

        if (request.Points < 1 || request.Points > 100)
        {
            return (false, "Question points must be between 1 and 100.", null);
        }

        var text = (request.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxQuestionTextLength)
        {
            return (false, $"Question text must be between 1 and {MaxQuestionTextLength} characters.", null);
        }

        string? explanation = string.IsNullOrWhiteSpace(request.Explanation) ? null : request.Explanation.Trim();
        if (explanation is not null && explanation.Length > MaxExplanationLength)
        {
            return (false, $"Explanation must be {MaxExplanationLength} characters or fewer.", null);
        }

        string? code = string.IsNullOrEmpty(request.Code) ? null : request.Code;
        if (code is not null && code.Length > MaxCodeLength)
        {
            return (false, $"Code block must be {MaxCodeLength} characters or fewer.", null);
        }

        string? tableJson = string.IsNullOrWhiteSpace(request.TableJson) ? null : request.TableJson.Trim();
        if (tableJson is not null)
        {
            if (tableJson.Length > MaxTableJsonLength)
            {
                return (false, $"TableJson must be {MaxTableJsonLength} characters or fewer.", null);
            }

            try
            {
                using var _ = JsonDocument.Parse(tableJson);
            }
            catch (JsonException)
            {
                return (false, "TableJson must be valid JSON.", null);
            }
        }

        if (request.ImageMediaId.HasValue)
        {
            if (request.ImageMediaId.Value == Guid.Empty)
            {
                return (false, "Invalid ImageMediaId.", null);
            }

            var media = await _dbContext.MediaFiles
                .AsNoTracking()
                .Where(m => m.Id == request.ImageMediaId.Value && m.DeletedAtUtc == null)
                .Select(m => new { m.OwnerUserId, m.ContentType })
                .FirstOrDefaultAsync(cancellationToken);

            if (media is null || !media.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Question image media file was not found or is not an image.", null);
            }

            if (!isAdmin && (!media.OwnerUserId.HasValue || media.OwnerUserId.Value != actorUserId))
            {
                return (false, "You can only attach image media files that you own.", null);
            }
        }

        var preparedOptions = new List<PreparedOption>();
        string? acceptedAnswersJson = null;

        if (questionType == ExamQuestionType.ShortAnswer)
        {
            var rawAnswers = request.AcceptedAnswers ?? [];
            var normalizedAnswers = rawAnswers
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim())
                .Distinct(request.IsCaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (normalizedAnswers.Count == 0 || normalizedAnswers.Count > MaxAcceptedAnswersCount)
            {
                return (false, $"ShortAnswer questions require between 1 and {MaxAcceptedAnswersCount} accepted answers.", null);
            }

            if (normalizedAnswers.Any(a => a.Length > MaxAcceptedAnswerLength))
            {
                return (false, $"Each accepted answer must be {MaxAcceptedAnswerLength} characters or fewer.", null);
            }

            acceptedAnswersJson = JsonSerializer.Serialize(normalizedAnswers);
        }
        else
        {
            var rawOptions = request.Options ?? [];
            if (questionType == ExamQuestionType.TrueFalse && rawOptions.Count != 2)
            {
                return (false, "TrueFalse questions must have exactly 2 options.", null);
            }

            if (questionType == ExamQuestionType.MultipleChoice && (rawOptions.Count < 2 || rawOptions.Count > 5))
            {
                return (false, "MultipleChoice questions must have between 2 and 5 options.", null);
            }

            if (questionType == ExamQuestionType.MultipleSelect && (rawOptions.Count < 2 || rawOptions.Count > 6))
            {
                return (false, "MultipleSelect questions must have between 2 and 6 options.", null);
            }

            foreach (var opt in rawOptions)
            {
                if (opt is null || string.IsNullOrWhiteSpace(opt.Text) || opt.Text.Trim().Length > MaxOptionTextLength)
                {
                    return (false, $"Every option must have text between 1 and {MaxOptionTextLength} characters.", null);
                }

                preparedOptions.Add(new PreparedOption(opt.Text.Trim(), opt.IsCorrect));
            }

            var correctCount = preparedOptions.Count(o => o.IsCorrect);
            if ((questionType == ExamQuestionType.MultipleChoice || questionType == ExamQuestionType.TrueFalse) && correctCount != 1)
            {
                return (false, "Single-choice questions must mark exactly 1 option as correct.", null);
            }

            if (questionType == ExamQuestionType.MultipleSelect && correctCount < 1)
            {
                return (false, "MultipleSelect questions must mark at least 1 option as correct.", null);
            }
        }

        return (
            true,
            null,
            new PreparedQuestion(
                displayOrder,
                questionType,
                request.Points,
                text,
                acceptedAnswersJson,
                questionType == ExamQuestionType.ShortAnswer && request.IsCaseSensitive,
                request.ImageMediaId,
                tableJson,
                code,
                explanation,
                preparedOptions));
    }

    private async Task<List<Guid>> InsertPreparedQuestionsAsync(
        Guid examVersionId,
        IReadOnlyList<PreparedQuestion> preparedQuestions,
        CancellationToken cancellationToken)
    {
        if (preparedQuestions.Count == 0)
        {
            return [];
        }

        var questionEntities = new List<ExamQuestion>(preparedQuestions.Count);
        var pendingCorrectOptionIds = new List<(ExamQuestion Question, Guid CorrectOptionId)>();

        foreach (var prepared in preparedQuestions)
        {
            var questionId = Guid.NewGuid();
            var question = new ExamQuestion
            {
                Id = questionId,
                ExamVersionId = examVersionId,
                DisplayOrder = prepared.DisplayOrder,
                Type = prepared.Type,
                Points = prepared.Points,
                Text = prepared.Text,
                CorrectOptionId = null,
                AcceptedAnswersJson = prepared.AcceptedAnswersJson,
                IsCaseSensitive = prepared.IsCaseSensitive,
                ImageMediaId = prepared.ImageMediaId,
                TableJson = prepared.TableJson,
                Code = prepared.Code,
                Explanation = prepared.Explanation
            };

            for (var i = 0; i < prepared.Options.Count; i++)
            {
                var opt = prepared.Options[i];
                var optionId = Guid.NewGuid();
                question.Options.Add(new ExamQuestionOption
                {
                    Id = optionId,
                    ExamQuestionId = questionId,
                    DisplayOrder = i + 1,
                    Text = opt.Text,
                    IsCorrect = opt.IsCorrect
                });

                if (opt.IsCorrect && (prepared.Type == ExamQuestionType.MultipleChoice || prepared.Type == ExamQuestionType.TrueFalse))
                {
                    pendingCorrectOptionIds.Add((question, optionId));
                }
            }

            questionEntities.Add(question);
        }

        _dbContext.ExamQuestions.AddRange(questionEntities);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (pendingCorrectOptionIds.Count > 0)
        {
            foreach (var (question, correctOptionId) in pendingCorrectOptionIds)
            {
                question.CorrectOptionId = correctOptionId;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return questionEntities.Select(q => q.Id).ToList();
    }

    private async Task ReplaceQuestionsOnVersionAsync(
        Guid examVersionId,
        IReadOnlyList<PreparedQuestion> preparedQuestions,
        CancellationToken cancellationToken)
    {
        var existingQuestions = await _dbContext.ExamQuestions
            .Include(q => q.Options)
            .Where(q => q.ExamVersionId == examVersionId)
            .ToListAsync(cancellationToken);

        if (existingQuestions.Count > 0)
        {
            foreach (var q in existingQuestions)
            {
                q.CorrectOptionId = null;
            }
            await _dbContext.SaveChangesAsync(cancellationToken);

            var allOptions = existingQuestions.SelectMany(q => q.Options).ToList();
            if (allOptions.Count > 0)
            {
                _dbContext.ExamQuestionOptions.RemoveRange(allOptions);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            _dbContext.ExamQuestions.RemoveRange(existingQuestions);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await InsertPreparedQuestionsAsync(examVersionId, preparedQuestions, cancellationToken);
    }

    private static List<PreparedQuestion> CloneExistingQuestionsAsPrepared(
        IReadOnlyList<ExamQuestion> existingQuestions)
    {
        return existingQuestions
            .OrderBy(q => q.DisplayOrder)
            .Select((q, index) => new PreparedQuestion(
                index + 1,
                q.Type,
                q.Points > 0 ? q.Points : 1,
                q.Text,
                q.AcceptedAnswersJson,
                q.IsCaseSensitive,
                q.ImageMediaId,
                q.TableJson,
                q.Code,
                q.Explanation,
                q.Options
                    .OrderBy(o => o.DisplayOrder)
                    .Select(o => new PreparedOption(
                        o.Text,
                        o.IsCorrect || (q.CorrectOptionId.HasValue && o.Id == q.CorrectOptionId.Value)))
                    .ToList()))
            .ToList();
    }

    private static GradedAnswerResult GradeSubmittedAnswer(
        VersionQuestionData question,
        SubmitExamAnswerItem submitted)
    {
        var validOptionIds = question.Options.Select(o => o.Id).ToHashSet();

        switch (question.Type)
        {
            case ExamQuestionType.MultipleChoice:
            case ExamQuestionType.TrueFalse:
            {
                Guid? chosenId = submitted.SelectedOptionId;
                if (!chosenId.HasValue && submitted.SelectedOptionIds is { Count: > 0 })
                {
                    if (submitted.SelectedOptionIds.Count > 1)
                    {
                        return GradedAnswerResult.Invalid("Single-choice questions accept at most one selected option.");
                    }
                    chosenId = submitted.SelectedOptionIds[0];
                }

                if (chosenId.HasValue)
                {
                    if (chosenId.Value == Guid.Empty || !validOptionIds.Contains(chosenId.Value))
                    {
                        return GradedAnswerResult.Invalid("One or more selected options do not belong to the specified question.");
                    }
                }

                var isCorrect = chosenId.HasValue
                    && (question.CorrectOptionIds.Contains(chosenId.Value)
                        || (question.CorrectOptionId.HasValue && chosenId.Value == question.CorrectOptionId.Value));

                return GradedAnswerResult.Valid(
                    isCorrect,
                    isCorrect ? question.Points : 0,
                    chosenId,
                    null,
                    null);
            }

            case ExamQuestionType.MultipleSelect:
            {
                var rawIds = submitted.SelectedOptionIds?.ToList() ?? [];
                if (rawIds.Count == 0 && submitted.SelectedOptionId.HasValue)
                {
                    rawIds.Add(submitted.SelectedOptionId.Value);
                }

                var distinctIds = new HashSet<Guid>();
                foreach (var id in rawIds)
                {
                    if (id == Guid.Empty || !validOptionIds.Contains(id))
                    {
                        return GradedAnswerResult.Invalid("One or more selected options do not belong to the specified question.");
                    }

                    if (!distinctIds.Add(id))
                    {
                        return GradedAnswerResult.Invalid("Duplicate option IDs in a multiple-select answer are not allowed.");
                    }
                }

                var isCorrect = distinctIds.Count > 0
                    && question.CorrectOptionIds.Count > 0
                    && distinctIds.SetEquals(question.CorrectOptionIds);

                var orderedSelected = question.Options
                    .Where(o => distinctIds.Contains(o.Id))
                    .Select(o => o.Id)
                    .ToList();

                return GradedAnswerResult.Valid(
                    isCorrect,
                    isCorrect ? question.Points : 0,
                    null,
                    orderedSelected.Count > 0 ? JsonSerializer.Serialize(orderedSelected) : null,
                    null);
            }

            case ExamQuestionType.ShortAnswer:
            {
                var trimmed = string.IsNullOrWhiteSpace(submitted.TextAnswer)
                    ? null
                    : submitted.TextAnswer.Trim();

                if (trimmed is not null && trimmed.Length > MaxTextAnswerLength)
                {
                    return GradedAnswerResult.Invalid($"TextAnswer must be {MaxTextAnswerLength} characters or fewer.");
                }

                var comparison = question.IsCaseSensitive
                    ? StringComparison.Ordinal
                    : StringComparison.OrdinalIgnoreCase;

                var isCorrect = trimmed is not null
                    && question.AcceptedAnswers.Any(accepted => string.Equals(trimmed, accepted, comparison));

                return GradedAnswerResult.Valid(
                    isCorrect,
                    isCorrect ? question.Points : 0,
                    null,
                    null,
                    trimmed);
            }

            default:
                return GradedAnswerResult.Invalid("Unsupported question type.");
        }
    }

    private static ExamAttemptResultResponse BuildResultResponse(
        Guid attemptId,
        Guid examId,
        Guid examVersionId,
        int versionNumber,
        string title,
        string description,
        int durationMinutes,
        DateTime startedAtUtc,
        DateTime submittedAtUtc,
        int score,
        int maxScore,
        int? passingScore,
        int totalQuestions,
        bool resultsVisible,
        bool correctAnswersVisible,
        IReadOnlyList<VersionQuestionData> questions,
        IReadOnlyDictionary<Guid, ExamAnswer> answersByQuestionId)
    {
        if (!resultsVisible)
        {
            return new ExamAttemptResultResponse
            {
                AttemptId = attemptId,
                ExamId = examId,
                ExamVersionId = examVersionId,
                VersionNumber = versionNumber,
                Title = title,
                Description = description,
                DurationMinutes = durationMinutes,
                StartedAtUtc = startedAtUtc,
                ExpiresAtUtc = startedAtUtc.AddMinutes(durationMinutes),
                SubmittedAtUtc = submittedAtUtc,
                Score = 0,
                MaxScore = maxScore,
                PassingScore = null,
                Passed = null,
                ResultsVisible = false,
                CorrectAnswersVisible = false,
                TotalQuestions = totalQuestions,
                Percentage = 0m,
                Questions = []
            };
        }

        var questionResults = questions.Select(question =>
        {
            answersByQuestionId.TryGetValue(question.Id, out var answer);
            var selectedIds = DeserializeOptionIds(answer?.SelectedOptionIdsJson);
            if (selectedIds.Count == 0 && answer?.SelectedOptionId is not null)
            {
                selectedIds = [answer.SelectedOptionId.Value];
            }

            var correctOptionIds = correctAnswersVisible
                ? question.Options
                    .Where(o => question.CorrectOptionIds.Contains(o.Id)
                        || (question.CorrectOptionId.HasValue && o.Id == question.CorrectOptionId.Value))
                    .Select(o => o.Id)
                    .ToList()
                : [];

            return new ExamQuestionResultResponse
            {
                QuestionId = question.Id,
                DisplayOrder = question.DisplayOrder,
                Type = question.Type.ToString(),
                Points = question.Points,
                EarnedPoints = answer?.EarnedPoints ?? 0,
                Text = question.Text,
                ImageMediaId = question.ImageMediaId,
                TableJson = question.TableJson,
                Code = question.Code,
                SelectedOptionId = answer?.SelectedOptionId,
                SelectedOptionIds = selectedIds,
                TextAnswer = answer?.TextAnswer,
                CorrectOptionId = correctAnswersVisible ? question.CorrectOptionId : null,
                CorrectOptionIds = correctOptionIds,
                AcceptedAnswers = correctAnswersVisible ? question.AcceptedAnswers : [],
                IsCorrect = answer?.IsCorrect ?? false,
                Explanation = correctAnswersVisible ? question.Explanation : null,
                AnsweredAtUtc = answer?.AnsweredAtUtc,
                Options = question.Options
            };
        }).ToList();

        bool? passed = passingScore.HasValue ? score >= passingScore.Value : null;

        return new ExamAttemptResultResponse
        {
            AttemptId = attemptId,
            ExamId = examId,
            ExamVersionId = examVersionId,
            VersionNumber = versionNumber,
            Title = title,
            Description = description,
            DurationMinutes = durationMinutes,
            StartedAtUtc = startedAtUtc,
            ExpiresAtUtc = startedAtUtc.AddMinutes(durationMinutes),
            SubmittedAtUtc = submittedAtUtc,
            Score = score,
            MaxScore = maxScore,
            PassingScore = passingScore,
            Passed = passed,
            ResultsVisible = true,
            CorrectAnswersVisible = correctAnswersVisible,
            TotalQuestions = totalQuestions,
            Percentage = CalculatePercentage(score, maxScore),
            Questions = questionResults
        };
    }

    private static ExamStatus? ParseStatusFilter(string? rawStatus)
    {
        if (string.IsNullOrWhiteSpace(rawStatus))
        {
            return null;
        }

        var trimmed = rawStatus.Trim();
        if (int.TryParse(trimmed, out _))
        {
            return null;
        }

        return Enum.TryParse<ExamStatus>(trimmed, ignoreCase: true, out var status) && Enum.IsDefined(status)
            ? status
            : null;
    }

    private static bool TryParseQuestionType(string? rawType, out ExamQuestionType questionType)
    {
        questionType = ExamQuestionType.MultipleChoice;
        if (string.IsNullOrWhiteSpace(rawType))
        {
            return true;
        }

        var trimmed = rawType.Trim();
        if (int.TryParse(trimmed, out _))
        {
            return false;
        }

        return Enum.TryParse(trimmed, ignoreCase: true, out questionType) && Enum.IsDefined(questionType);
    }

    private static IReadOnlyList<string> DeserializeAcceptedAnswers(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static IReadOnlyList<Guid> DeserializeOptionIds(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static decimal CalculatePercentage(int score, int maxScore)
    {
        if (maxScore <= 0)
        {
            return 0m;
        }

        var clampedScore = Math.Clamp(score, 0, maxScore);
        return Math.Round((decimal)clampedScore * 100m / maxScore, 2);
    }

    private sealed class VersionQuestionData
    {
        public Guid Id { get; init; }
        public int DisplayOrder { get; init; }
        public ExamQuestionType Type { get; init; }
        public int Points { get; init; }
        public string Text { get; init; } = string.Empty;
        public Guid? ImageMediaId { get; init; }
        public string? TableJson { get; init; }
        public string? Code { get; init; }
        public Guid? CorrectOptionId { get; init; }
        public HashSet<Guid> CorrectOptionIds { get; init; } = [];
        public IReadOnlyList<string> AcceptedAnswers { get; init; } = [];
        public bool IsCaseSensitive { get; init; }
        public string? Explanation { get; init; }
        public IReadOnlyList<ExamQuestionOptionResponse> Options { get; init; } = [];
    }

    private sealed record PreparedOption(string Text, bool IsCorrect);

    private sealed class PreparedQuestion
    {
        public PreparedQuestion(
            int displayOrder,
            ExamQuestionType type,
            int points,
            string text,
            string? acceptedAnswersJson,
            bool isCaseSensitive,
            Guid? imageMediaId,
            string? tableJson,
            string? code,
            string? explanation,
            List<PreparedOption> options)
        {
            DisplayOrder = displayOrder;
            Type = type;
            Points = points;
            Text = text;
            AcceptedAnswersJson = acceptedAnswersJson;
            IsCaseSensitive = isCaseSensitive;
            ImageMediaId = imageMediaId;
            TableJson = tableJson;
            Code = code;
            Explanation = explanation;
            Options = options;
        }

        public int DisplayOrder { get; set; }
        public ExamQuestionType Type { get; }
        public int Points { get; }
        public string Text { get; }
        public string? AcceptedAnswersJson { get; }
        public bool IsCaseSensitive { get; }
        public Guid? ImageMediaId { get; }
        public string? TableJson { get; }
        public string? Code { get; }
        public string? Explanation { get; }
        public List<PreparedOption> Options { get; }
    }

    private sealed record ExamSettingsValidation(
        bool IsValid,
        string? ErrorMessage,
        string Title = "",
        string Description = "",
        int? PassingScore = null,
        DateTime? StartsAtUtc = null,
        DateTime? EndsAtUtc = null,
        ExamStatus? RequestedStatus = null)
    {
        public static ExamSettingsValidation Invalid(string errorMessage) => new(false, errorMessage);
    }

    private sealed record GradedAnswerResult(
        bool IsValid,
        string? ErrorMessage,
        bool IsCorrect,
        int EarnedPoints,
        Guid? SelectedOptionId,
        string? SelectedOptionIdsJson,
        string? TextAnswer)
    {
        public static GradedAnswerResult Invalid(string errorMessage) =>
            new(false, errorMessage, false, 0, null, null, null);

        public static GradedAnswerResult Valid(
            bool isCorrect,
            int earnedPoints,
            Guid? selectedOptionId,
            string? selectedOptionIdsJson,
            string? textAnswer) =>
            new(true, null, isCorrect, earnedPoints, selectedOptionId, selectedOptionIdsJson, textAnswer);
    }
}
