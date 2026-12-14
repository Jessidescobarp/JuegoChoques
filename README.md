# Juego de choques

- `game/`  Juego en Unity (C#). La escena se crea por código.
- `app/`   App en React Native (menú y ranking).
- `api/`   API en ASP.NET Core (.NET 10).
- `tests/` Pruebas de las reglas de daño y puntaje.

## API
Los puntajes se guardan en PostgreSQL. Para desarrollo se levanta con Docker Desktop:

    docker compose up -d
    dotnet run --project api

La API crea las tablas sola al arrancar (migraciones de EF Core). La conexión está en
`api/appsettings.Development.json`; en otros entornos se pasa con la variable
`ConnectionStrings__Scores`.

Pruebas:

    dotnet test tests                                  # todas (requiere Docker)
    dotnet test tests --filter Category!=Integration   # solo reglas del juego, sin Docker

Si cambias el modelo de datos, crea una migración:

    dotnet tool restore
    dotnet ef migrations add NombreDelCambio --project api --output-dir Data/Migrations
En VS Code: F5 con "API (.NET)".

## Juego
1. Instalar Unity Hub y Unity 6.7 LTS (con los módulos Web y Android).
2. Unity Hub > Add project from disk > `game`.
3. Abrir y pulsar Play. Flechas para conducir.
4. Depurar: VS Code > "Juego (adjuntar a Unity)" y poner un punto de interrupción en `CarController.OnCollisionEnter`.

Si el juego dice "API sin conexión": Project Settings > Player > Allow downloads over HTTP > Always allowed (solo en desarrollo).

## App
Requiere Node 22.11+, Android Studio (SDK y emulador) y JDK 17.

    cd app
    npm install
    npm run android

El emulador llega a la API en `http://10.0.2.2:5080`.

## Pendiente
- Incrustar Unity en la app (Unity as a Library + `@azesmway/react-native-unity`).
  Requiere exportar antes el juego desde Unity.

## Depuración en VS Code
Copiar `launch.json`, `tasks.json` y `extensions.json` (enviados por el chat) a la carpeta `.vscode` de este proyecto.
