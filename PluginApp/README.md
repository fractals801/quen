# PluginApp - Aplicación Web con Sistema de Plugins en C#

Aplicación web desarrollada en **C# .NET 8** que permite la creación y ejecución de plugins en tiempo real, con autenticación por roles y base de datos MySQL.

## Características

- 🔐 **Autenticación segura** con BCrypt para hashing de contraseñas
- 👥 **Sistema de roles**: Admin, Developer, User
- 🔌 **Sistema de plugins** con compilación y ejecución en runtime
- 🗄️ **Base de datos MySQL** para almacenamiento persistente
- 🎨 **Frontend moderno** con Bootstrap 5.3.2
- ⚡ **JavaScript Vanilla ES6** sin dependencias (no usa jQuery)

## Requisitos

- .NET 8 SDK
- MySQL Server 8.0+
- Navegador web moderno

## Instalación

### 1. Configurar MySQL

```sql
CREATE DATABASE pluginapp;
-- El usuario y contraseña se configuran en appsettings.json
```

### 2. Configurar la conexión

Edita `appsettings.json` con tus credenciales de MySQL:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=pluginapp;User=tu_usuario;Password=tu_password;"
  }
}
```

### 3. Restaurar paquetes y compilar

```bash
cd PluginApp
dotnet restore
dotnet build
```

### 4. Ejecutar la aplicación

```bash
dotnet run
```

La aplicación estará disponible en `http://localhost:5000` o `https://localhost:5001`

## Credenciales por defecto

- **Usuario**: `admin`
- **Contraseña**: `admin123`

## Roles del sistema

| Rol | Permisos |
|-----|----------|
| **Admin** | CRUD completo de plugins, gestión de usuarios, eliminar plugins |
| **Developer** | Crear y editar plugins, ejecutar plugins |
| **User** | Ver y ejecutar plugins |

## Crear un Plugin

Los plugins deben seguir esta estructura:

```csharp
using System;

public class Plugin
{
    public string Name => "Mi Plugin";
    public string Description => "Descripción del plugin";
    
    public object Execute(params object[] parameters)
    {
        // Tu lógica aquí
        return "Resultado del plugin";
    }
}
```

### Ejemplo de plugin útil:

```csharp
using System;
using System.Linq;

public class Plugin
{
    public string Name => "Calculadora";
    public string Description => "Realiza operaciones matemáticas";
    
    public object Execute(params object[] parameters)
    {
        if (parameters.Length >= 3)
        {
            double a = Convert.ToDouble(parameters[0]);
            string op = parameters[1].ToString();
            double b = Convert.ToDouble(parameters[2]);
            
            return op switch
            {
                "+" => a + b,
                "-" => a - b,
                "*" => a * b,
                "/" => b != 0 ? a / b : "Error: división por cero",
                _ => "Operación no válida"
            };
        }
        return "Proporciona: numero1, operacion, numero2";
    }
}
```

## API Endpoints

### Autenticación
- `POST /api/auth/login` - Iniciar sesión
- `POST /api/auth/logout` - Cerrar sesión
- `GET /api/auth/current` - Obtener usuario actual

### Plugins
- `GET /api/plugins` - Listar todos los plugins
- `GET /api/plugins/{id}` - Obtener plugin por ID
- `POST /api/plugins` - Crear nuevo plugin (Admin/Developer)
- `PUT /api/plugins/{id}` - Actualizar plugin (Admin/Developer)
- `DELETE /api/plugins/{id}` - Eliminar plugin (Admin)
- `POST /api/plugins/{id}/execute` - Ejecutar plugin

## Estructura del proyecto

```
PluginApp/
├── Controllers/
│   ├── AuthController.cs      # Autenticación
│   └── PluginsController.cs   # Gestión de plugins
├── Models/
│   └── User.cs                # Modelos de datos
├── Services/
│   ├── AuthService.cs         # Servicio de autenticación
│   ├── DatabaseService.cs     # Acceso a MySQL
│   └── PluginService.cs       # Compilación y ejecución de plugins
├── wwwroot/
│   ├── dashboard.html         # Panel principal
│   ├── login.html             # Página de login
│   └── js/
│       ├── app.js             # Lógica del dashboard
│       └── login.js           # Lógica de login
├── Program.cs                 # Configuración de la app
└── appsettings.json           # Configuración
```

## Tecnologías utilizadas

- **Backend**: C# .NET 8, ASP.NET Core
- **Base de datos**: MySQL con MySqlConnector
- **Seguridad**: BCrypt.Net-Next para hashing
- **Compilación dinámica**: Microsoft.CodeAnalysis.CSharp (Roslyn)
- **Frontend**: HTML5, CSS3, JavaScript ES6
- **UI Framework**: Bootstrap 5.3.2
- **Iconos**: Bootstrap Icons

## Notas de seguridad

⚠️ **Importante**: La ejecución de plugins en runtime conlleva riesgos de seguridad. En producción:
- Implementa sandboxing para aislar la ejecución de código
- Valida exhaustivamente el código antes de compilar
- Considera usar AppDomains o contenedores para aislamiento
- Limita los permisos de ejecución según roles

## Licencia

MIT License
