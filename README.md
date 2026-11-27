# AutoCare — Módulo de Autenticación Segura (AA01)

Proyecto **ASP.NET Core MVC** con **ASP.NET Core Identity**, roles (`Administrador` / `Cliente`), bloqueo por intentos fallidos, recuperación de contraseña mediante envío real por **SMTP** y vistas estilizadas para **AutoCare**.

## Estructura del repositorio
- `Controllers/`: `AccountController.cs`, `HomeController.cs` (y controladores de perfil/usuarios si aplican).
- `Services/`: `AuthService.cs`, `IAuthService.cs`, `SmtpEmailService.cs`, `IEmailService.cs`.
- `ViewModels/`: `LoginViewModel.cs`, `RegisterViewModel.cs`, `ForgotPasswordViewModel.cs`, `ResetPasswordViewModel.cs`, etc.
- `Views/`: `Shared/_Layout.cshtml`, `Home/Index.cshtml`, `Home/AreaPersonal.cshtml`, `Account/Login.cshtml`, `Account/Register.cshtml`, `Account/ForgotPassword.cshtml`, `Account/ResetPassword.cshtml`.
- `Migrations/`: Migraciones de Entity Framework Core.
- `database/init-autocare-identity.sql`: Script SQL de apoyo para preparar/verificar la base de datos.

## Configuración sin secretos
1. En `appsettings.json` (o variables de entorno / User Secrets), configura `ConnectionStrings:DefaultConnection` y la sección `SmtpSettings` usando marcadores o tu propia cuenta de prueba **sin subir contraseñas reales ni App Passwords** al repositorio:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=AutoCareIdentityDb;Trusted_Connection=True;MultipleActiveResultSets=true"
     },
     "SmtpSettings": {
       "Host": "smtp.gmail.com",
       "Port": 587,
       "EnableSsl": true,
       "SenderEmail": "tu-correo-prueba@ejemplo.com",
       "SenderName": "AutoCare Soporte",
       "Username": "tu-correo-prueba@ejemplo.com",
       "Password": "AQUI_NO_SUBIR_CLAVE_REAL"
     }
   }