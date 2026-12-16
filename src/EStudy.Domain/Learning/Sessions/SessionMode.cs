namespace EStudy.Domain.Learning;

// UC-06 (FR-05, BR-019–020, BR-025): one learning session pins a learner
// to an enrollment + lesson version and freezes the lesson content it
// started with, so later version changes never rewrite history. The
// three modes are recorded at start; exercises (UC-20) and answering
// (UC-07) give Practice/Test their distinct behavior later.
public enum SessionMode
{
    Study,
    Practice,
    Test,
}
