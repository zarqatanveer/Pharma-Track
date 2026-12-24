namespace Pharma_Track.Data;

public static class AppClaims
{
    public const string MaxDiscountPercent = "max_discount_percent";
    public const decimal DefaultMaxDiscountPercent = 10m;   // used when a Cashier has no claim yet
}