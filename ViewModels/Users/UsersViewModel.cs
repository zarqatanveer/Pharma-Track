namespace Pharma_Track.ViewModels.Users;

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "None";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal? DiscountLimit { get; set; }   // only for Cashiers
}

public class UsersIndexViewModel
{
    public string CurrentUserId { get; set; } = string.Empty;
    public List<UserListItemViewModel> Users { get; set; } = new();
}