using EStudy.Application.Content;
using EStudy.Application.Content.Authoring;
using EStudy.Application.Content.EditorialReview;
using EStudy.Application.Content.Materials;
using EStudy.Application.Content.QuestionBank;
using EStudy.Infrastructure.Content.Authoring;
using EStudy.Infrastructure.Content.EditorialReview;
using EStudy.Infrastructure.Content.Materials;
using EStudy.Infrastructure.Content.QuestionBank;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Content;

internal static class ContentAuthoringRegistration
{
    internal static IServiceCollection AddContentAuthoring(
        this IServiceCollection services
    )
    {
        services.AddScoped<CourseDraftService>();
        services.AddScoped<LessonContentService>();
        services.AddScoped<CourseDraftMutationService>();
        services.AddScoped<CourseSubmissionService>();
        services.AddScoped<CourseScoringService>();
        services.AddScoped<EditorialDecisionService>();
        services.AddScoped<CoursePublicationService>();
        services.AddScoped<ICourseDraftStore, SqlCourseDraftStore>();
        services.AddScoped<ICourseDraftEditor, CourseDraftEditorService>();

        services.AddScoped<IQuestionBankQueries, QuestionBankQueries>();
        services.AddScoped<SqlQuestionBankStore>();
        services.AddScoped<IQuestionBankPersistence>(provider =>
            provider.GetRequiredService<SqlQuestionBankStore>()
        );
        services.AddScoped<IQuizQuestionSource>(provider =>
            provider.GetRequiredService<SqlQuestionBankStore>()
        );
        services.AddScoped<IQuestionBankCommands, QuestionBankCommandService>();
        services.AddScoped<ICourseQuizAuthoring, CourseQuizAuthoringService>();

        services.AddScoped<StudyMaterialQueries>();
        services.AddScoped<StudyMaterialQueryService>();
        services.AddScoped<IStudyMaterialReader>(provider =>
            provider.GetRequiredService<StudyMaterialQueries>()
        );
        services.AddScoped<IStudyMaterialCatalog>(provider =>
            provider.GetRequiredService<StudyMaterialQueries>()
        );
        services.AddScoped<
            IStudyMaterialPersistence,
            SqlStudyMaterialPersistence
        >();
        services.AddScoped<
            IStudyMaterialVocabularyStore,
            SqlStudyMaterialVocabularyStore
        >();
        services.AddScoped<
            IStudyMaterialCommands,
            StudyMaterialCommandService
        >();
        services.AddScoped<
            IEditorialAssignmentPersistence,
            SqlEditorialAssignmentPersistence
        >();
        services.AddScoped<IEditorialAssignments, EditorialAssignmentService>();
        return services;
    }
}
