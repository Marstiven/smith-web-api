# Smith Style - Backend API

Este repositorio contiene exclusivamente el **Backend** (API RESTful) para la plataforma Smith Style. 
Está construido utilizando **ASP.NET Core 8** y expone los servicios necesarios para la gestión de inventario, ventas, servicios, reservas y autenticación de usuarios.

## Repositorio Frontend
El cliente web (Frontend) construido en React/Vite se encuentra en un repositorio separado:
[smith-style-web](https://github.com/Marstiven/smith-style-web)

## Tecnologías Principales
- **Framework:** .NET 8.0 / ASP.NET Core Web API
- **Base de Datos:** SQL Server (Entity Framework Core)
- **Autenticación:** JWT (JSON Web Tokens) con HttpOnly cookies
- **Arquitectura:** Patrón N-Capas con Inyección de Dependencias, DTOs y Servicios.

## Estructura del Proyecto
- `Controllers/`: Puntos de entrada de la API HTTP.
- `Models/`: Entidades de dominio de la base de datos.
- `DTOs/`: Objetos de Transferencia de Datos para la comunicación con el cliente.
- `Services/`: Lógica de negocio y reglas de la aplicación.
- `Data/`: Configuración del `DbContext` de Entity Framework.

## Cómo ejecutar localmente
1. Restaurar paquetes:
   ```bash
   dotnet restore
   ```
2. Ejecutar la aplicación:
   ```bash
   dotnet run
   ```
La API se ejecutará en los puertos configurados (usualmente `https://localhost:7073` o `https://localhost:7000`).