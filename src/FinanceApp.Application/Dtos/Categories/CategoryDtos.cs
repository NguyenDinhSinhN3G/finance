namespace FinanceApp.Application.Dtos.Categories;

public class CategoryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public bool IsSystem { get; set; }
    public Guid? ParentId { get; set; }
}

public class CreateCategoryRequestDto
{
    public string Name { get; set; } = string.Empty;
    /// <summary>When true, creates a system category (Admin only).</summary>
    public bool IsSystem { get; set; }
}

public class UpdateCategoryRequestDto
{
    public string Name { get; set; } = string.Empty;
}
