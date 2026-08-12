namespace InventoryAPI.Common
{
    public record ApiResponseDto<T>(
    T? Data,
    bool Success = true,
    string Message = "",
    List<string>? Errors = null
     );
}
