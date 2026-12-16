namespace EStudy.Application.Learning;

public sealed record CourseTuitionPolicy(bool Enabled)
{
    public int Price(int priceVnd) => Enabled ? priceVnd : 0;

    public bool? PaidFilter(bool? paid) => Enabled ? paid : null;
}
