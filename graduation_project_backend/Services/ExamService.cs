using System.Linq.Expressions;
using graduation_project_backend.Data;
using graduation_project_backend.DTOs.Exam;
using graduation_project_backend.Models.Exam;
using graduation_project_backend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace graduation_project_backend.Services;

public sealed class ExamService : IExamService
{
    private readonly ApplicationDbContext _dbContext;

    private static readonly Expression<Func<Exam, bool>> AvailableExamFilter =
        exam => exam.DeletedAtUtc == null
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

        if (communityId.HasValue)
        {
            query = query.Where(exam => exam.CommunityId == communityId.Value);
        }

        if (branchId.HasValue)
        {
            query = query.Where(exam => exam.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(exam => exam.Versions
                .Where(version => version.Questions.Any())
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
                AttemptCount = exam.Attempts.Count(),
                LatestVersion = exam.Versions
                    .Where(version => version.Questions.Any())
                    .OrderByDescending(version => version.VersionNumber)
                    .Select(version => new
                    {
                        version.Id,
                        version.VersionNumber,
                        version.Title,
                        version.Description,
                        version.DurationMinutes,
                        QuestionCount = version.Questions.Count()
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
                LatestVersionId = item.LatestVersion!.Id,
                VersionNumber = item.LatestVersion.VersionNumber,
                Title = item.LatestVersion.Title,
                Description = item.LatestVersion.Description,
                DurationMinutes = item.LatestVersion.DurationMinutes,
                QuestionCount = item.LatestVersion.QuestionCount,
                AttemptCount = item.AttemptCount,
                CreatedAtUtc = item.Exam.CreatedAtUtc,
                UpdatedAtUtc = item.Exam.UpdatedAtUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ExamDetailResponse?> GetExamByIdAsync(
        Guid examId,
        CancellationToken cancellationToken = default)
    {
        var exam = await _dbContext.Exams
            .AsNoTracking()
            .Where(AvailableExamFilter)
            .Where(item => item.Id == examId)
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
                item.CreatedAtUtc,
                item.UpdatedAtUtc,
                LatestVersion = item.Versions
                    .Where(version => version.Questions.Any())
                    .OrderByDescending(version => version.VersionNumber)
                    .Select(version => new
                    {
                        version.Id,
                        version.VersionNumber,
                        version.Title,
                        version.Description,
                        version.DurationMinutes,
                        QuestionCount = version.Questions.Count()
                    })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (exam?.LatestVersion is null)
        {
            return null;
        }

        var questions = await QueryQuestionsForVersionAsync(exam.LatestVersion.Id, cancellationToken);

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
            LatestVersionId = exam.LatestVersion.Id,
            VersionNumber = exam.LatestVersion.VersionNumber,
            Title = exam.LatestVersion.Title,
            Description = exam.LatestVersion.Description,
            DurationMinutes = exam.LatestVersion.DurationMinutes,
            QuestionCount = exam.LatestVersion.QuestionCount,
            CreatedAtUtc = exam.CreatedAtUtc,
            UpdatedAtUtc = exam.UpdatedAtUtc,
            Questions = questions
        };
    }

    public async Task<ExamAttemptDetailResponse?> StartAttemptAsync(
        Guid userId,
        Guid examId,
        CancellationToken cancellationToken = default)
    {
        var latestVersion = await _dbContext.Exams
            .AsNoTracking()
            .Where(AvailableExamFilter)
            .Where(exam => exam.Id == examId)
            .Select(exam => exam.Versions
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
                    QuestionCount = version.Questions.Count()
                })
                .FirstOrDefault())
            .FirstOrDefaultAsync(cancellationToken);

        if (latestVersion is null || latestVersion.QuestionCount <= 0)
        {
            return null;
        }

        var startedAtUtc = DateTime.UtcNow;
        var attempt = new ExamAttempt
        {
            Id = Guid.NewGuid(),
            ExamId = latestVersion.ExamId,
            ExamVersionId = latestVersion.Id,
            UserId = userId,
            StartedAtUtc = startedAtUtc,
            TotalQuestions = latestVersion.QuestionCount
        };

        _dbContext.ExamAttempts.Add(attempt);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var questions = await QueryQuestionsForVersionAsync(latestVersion.Id, cancellationToken);
        var expiresAtUtc = startedAtUtc.AddMinutes(latestVersion.DurationMinutes);

        return new ExamAttemptDetailResponse
        {
            AttemptId = attempt.Id,
            ExamId = attempt.ExamId,
            ExamVersionId = attempt.ExamVersionId,
            VersionNumber = latestVersion.VersionNumber,
            Title = latestVersion.Title,
            Description = latestVersion.Description,
            DurationMinutes = latestVersion.DurationMinutes,
            StartedAtUtc = startedAtUtc,
            ExpiresAtUtc = expiresAtUtc,
            SubmittedAtUtc = null,
            IsSubmitted = false,
            IsExpired = false,
            Score = null,
            TotalQuestions = attempt.TotalQuestions,
            Questions = questions
        };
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
                attempt.ExamVersion.DurationMinutes,
                attempt.StartedAtUtc,
                attempt.SubmittedAtUtc,
                attempt.Score,
                attempt.TotalQuestions
            })
            .ToListAsync(cancellationToken);

        return rows.Select(row =>
        {
            var expiresAtUtc = row.StartedAtUtc.AddMinutes(row.DurationMinutes);
            var isSubmitted = row.SubmittedAtUtc.HasValue;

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
                Score = row.Score,
                TotalQuestions = row.TotalQuestions,
                Percentage = row.Score.HasValue
                    ? CalculatePercentage(row.Score.Value, row.TotalQuestions)
                    : null
            };
        }).ToList();
    }

    public async Task<ExamAttemptReadResult> GetAttemptByIdAsync(
        Guid userId,
        Guid attemptId,
        CancellationToken cancellationToken = default)
    {
        var attempt = await _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(item => item.Id == attemptId)
            .Select(item => new
            {
                item.Id,
                item.UserId,
                item.ExamId,
                item.ExamVersionId,
                item.ExamVersion.VersionNumber,
                item.ExamVersion.Title,
                item.ExamVersion.Description,
                item.ExamVersion.DurationMinutes,
                item.StartedAtUtc,
                item.SubmittedAtUtc,
                item.Score,
                item.TotalQuestions
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (attempt is null)
        {
            return new ExamAttemptReadResult(ExamAttemptAccessStatus.NotFound, null);
        }

        if (attempt.UserId != userId)
        {
            return new ExamAttemptReadResult(ExamAttemptAccessStatus.Forbidden, null);
        }

        var questions = await QueryQuestionsForVersionAsync(attempt.ExamVersionId, cancellationToken);
        var expiresAtUtc = attempt.StartedAtUtc.AddMinutes(attempt.DurationMinutes);
        var isSubmitted = attempt.SubmittedAtUtc.HasValue;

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
                IsExpired = !isSubmitted && DateTime.UtcNow > expiresAtUtc,
                Score = attempt.Score,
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
                item.ExamId,
                item.ExamVersionId,
                item.StartedAtUtc,
                item.SubmittedAtUtc,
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

        var versionQuestions = await _dbContext.ExamQuestions
            .AsNoTracking()
            .Where(question => question.ExamVersionId == attempt.ExamVersionId)
            .OrderBy(question => question.DisplayOrder)
            .Select(question => new VersionQuestionData
            {
                Id = question.Id,
                DisplayOrder = question.DisplayOrder,
                Text = question.Text,
                ImageMediaId = question.ImageMediaId,
                TableJson = question.TableJson,
                Code = question.Code,
                CorrectOptionId = question.CorrectOptionId,
                Explanation = question.Explanation,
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

        var questionsById = versionQuestions.ToDictionary(question => question.Id);
        var validOptionIdsByQuestion = versionQuestions.ToDictionary(
            question => question.Id,
            question => question.Options.Select(option => option.Id).ToHashSet());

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

            if (submitted.SelectedOptionId.HasValue)
            {
                if (submitted.SelectedOptionId.Value == Guid.Empty ||
                    !validOptionIdsByQuestion[question.Id].Contains(submitted.SelectedOptionId.Value))
                {
                    return new ExamSubmitResult(
                        ExamSubmitStatus.InvalidSubmission,
                        null,
                        "One or more selected options do not belong to the specified question.");
                }
            }

            var isCorrect = question.CorrectOptionId.HasValue
                && submitted.SelectedOptionId.HasValue
                && submitted.SelectedOptionId.Value == question.CorrectOptionId.Value;

            if (isCorrect)
            {
                score++;
            }

            answerEntities.Add(new ExamAnswer
            {
                Id = Guid.NewGuid(),
                ExamAttemptId = attempt.Id,
                ExamVersionId = attempt.ExamVersionId,
                ExamQuestionId = question.Id,
                SelectedOptionId = submitted.SelectedOptionId,
                IsCorrect = isCorrect,
                AnsweredAtUtc = nowUtc
            });
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var updatedRows = await _dbContext.ExamAttempts
            .Where(item => item.Id == attempt.Id
                && item.UserId == userId
                && item.SubmittedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.SubmittedAtUtc, (DateTime?)nowUtc)
                    .SetProperty(item => item.Score, (int?)score),
                cancellationToken);

        if (updatedRows == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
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
                await transaction.RollbackAsync(cancellationToken);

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

        await transaction.CommitAsync(cancellationToken);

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
            attempt.TotalQuestions,
            versionQuestions,
            answersByQuestionId);

        return new ExamSubmitResult(ExamSubmitStatus.Succeeded, resultDto);
    }

    public async Task<ExamResultReadResult> GetAttemptResultAsync(
        Guid userId,
        Guid attemptId,
        CancellationToken cancellationToken = default)
    {
        var attempt = await _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(item => item.Id == attemptId)
            .Select(item => new
            {
                item.Id,
                item.UserId,
                item.ExamId,
                item.ExamVersionId,
                item.ExamVersion.VersionNumber,
                item.ExamVersion.Title,
                item.ExamVersion.Description,
                item.ExamVersion.DurationMinutes,
                item.StartedAtUtc,
                item.SubmittedAtUtc,
                item.Score,
                item.TotalQuestions
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (attempt is null)
        {
            return new ExamResultReadResult(ExamResultReadStatus.NotFound, null);
        }

        if (attempt.UserId != userId)
        {
            return new ExamResultReadResult(ExamResultReadStatus.Forbidden, null);
        }

        if (!attempt.SubmittedAtUtc.HasValue || !attempt.Score.HasValue)
        {
            return new ExamResultReadResult(ExamResultReadStatus.NotSubmittedYet, null);
        }

        var versionQuestions = await _dbContext.ExamQuestions
            .AsNoTracking()
            .Where(question => question.ExamVersionId == attempt.ExamVersionId)
            .OrderBy(question => question.DisplayOrder)
            .Select(question => new VersionQuestionData
            {
                Id = question.Id,
                DisplayOrder = question.DisplayOrder,
                Text = question.Text,
                ImageMediaId = question.ImageMediaId,
                TableJson = question.TableJson,
                Code = question.Code,
                CorrectOptionId = question.CorrectOptionId,
                Explanation = question.Explanation,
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

        var answers = await _dbContext.ExamAnswers
            .AsNoTracking()
            .Where(answer => answer.ExamAttemptId == attempt.Id)
            .ToListAsync(cancellationToken);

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
            attempt.TotalQuestions,
            versionQuestions,
            answersByQuestionId);

        return new ExamResultReadResult(ExamResultReadStatus.Succeeded, resultDto);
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
        int totalQuestions,
        IReadOnlyList<VersionQuestionData> questions,
        IReadOnlyDictionary<Guid, ExamAnswer> answersByQuestionId)
    {
        var questionResults = questions.Select(question =>
        {
            answersByQuestionId.TryGetValue(question.Id, out var answer);

            return new ExamQuestionResultResponse
            {
                QuestionId = question.Id,
                DisplayOrder = question.DisplayOrder,
                Text = question.Text,
                ImageMediaId = question.ImageMediaId,
                TableJson = question.TableJson,
                Code = question.Code,
                SelectedOptionId = answer?.SelectedOptionId,
                CorrectOptionId = question.CorrectOptionId,
                IsCorrect = answer?.IsCorrect ?? false,
                Explanation = question.Explanation,
                AnsweredAtUtc = answer?.AnsweredAtUtc,
                Options = question.Options
            };
        }).ToList();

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
            TotalQuestions = totalQuestions,
            Percentage = CalculatePercentage(score, totalQuestions),
            Questions = questionResults
        };
    }

    private static decimal CalculatePercentage(int score, int totalQuestions)
    {
        if (totalQuestions <= 0)
        {
            return 0m;
        }

        var clampedScore = Math.Clamp(score, 0, totalQuestions);
        return Math.Round((decimal)clampedScore * 100m / totalQuestions, 2);
    }

    private sealed class VersionQuestionData
    {
        public Guid Id { get; init; }
        public int DisplayOrder { get; init; }
        public string Text { get; init; } = string.Empty;
        public Guid? ImageMediaId { get; init; }
        public string? TableJson { get; init; }
        public string? Code { get; init; }
        public Guid? CorrectOptionId { get; init; }
        public string? Explanation { get; init; }
        public IReadOnlyList<ExamQuestionOptionResponse> Options { get; init; } = [];
    }
}
