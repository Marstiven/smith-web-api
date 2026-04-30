using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SmithStyleApp.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public IndexModel(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [BindProperty]
        public LoginRequest LoginData { get; set; } = new();

        public string ErrorMessage { get; set; } = string.Empty;

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            // 1. Creamos el cliente que configuramos en Program.cs
            var client = _httpClientFactory.CreateClient("MyAppi");

            // 2. Enviamos los datos a tu AuthController de la API
            var response = await client.PostAsJsonAsync("Auth/login", LoginData);

            if (response.IsSuccessStatusCode)
            {
                // 3. Leemos el token que nos devuelve la API
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();

                // Por ahora, lo guardamos en un mensaje de éxito para probar
                TempData["Token"] = result?.Token;

                // Aquí es donde luego redirigiremos a la página de Tareas
                return RedirectToPage("Privacy");
            }

            ErrorMessage = "Usuario o contraseña incorrectos.";
            return Page();
        }

        // DTOs internos para la comunicación
        public class LoginRequest
        {
            public string Username { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        public class LoginResponse
        {
            public string Token { get; set; } = string.Empty;
        }
    }
}
