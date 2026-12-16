namespace EStudy.Application.Identity.Accounts;

public interface ITrialAccountProvider
{
    TrialAccountCredentials? Find();
}
