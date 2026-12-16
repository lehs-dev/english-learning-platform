using EStudy.Application.Common;

namespace EStudy.Application.SelfStudy.Vocabulary;

public static class VocabularyBankErrors
{
    public static UseCaseException Conflict() =>
        new(
            409,
            "retention.bank_changed",
            "Kho từ vừa thay đổi. Hãy tải lại để tiếp tục."
        );
}
