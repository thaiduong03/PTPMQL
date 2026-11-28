namespace DemoMVC.Filters;

/// <summary>
/// Action chỉ yêu cầu đăng nhập, không cần được cấp quyền động
/// (ví dụ: đăng xuất). Action này không xuất hiện trong trang phân quyền.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
public sealed class AuthenticatedOnlyAttribute : Attribute
{
}
