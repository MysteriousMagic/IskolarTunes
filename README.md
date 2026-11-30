# IskolarTunes

## Database and host configuration

The application requires a SQL Server connection string named `DefaultConnection`. It is intentionally not stored in `appsettings.json`, because the SQL Server instance and credentials vary by environment. SSMS 22 can be used to manage the database, but the application itself also needs direct connection details for the same SQL Server instance.

For local development, store the connection string in .NET User Secrets (do not commit it):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=<YOUR_SQL_SERVER_INSTANCE>;Database=IskolarTunesDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

Replace `<YOUR_SQL_SERVER_INSTANCE>` with the server name shown in SSMS, including the instance name if applicable. `TrustServerCertificate=True` is intended only for local development. For deployment, configure `ConnectionStrings__DefaultConnection` through the hosting provider's secret/environment-variable settings and use the SQL Server TLS configuration appropriate for that environment.

`AllowedHosts` defaults to `localhost;127.0.0.1`. Set it to the real host name(s) for each deployed environment using the `AllowedHosts` configuration value. Do not use `*` in production unless accepting arbitrary host headers is intentional.

## Database seeding

After applying the EF migrations, application startup idempotently ensures the `Listener`, `Artist`, and `Admin` roles and the 44 built-in genres exist. To create or promote the configured admin account locally, set its email and a strong password in User Secrets:

```powershell
dotnet user-secrets set "App:AdminEmail" "<YOUR_ADMIN_EMAIL>"
dotnet user-secrets set "Seed:AdminPassword" "<YOUR_STRONG_ADMIN_PASSWORD>"
```

If either value is missing, the app logs a warning and skips admin account creation. Existing account passwords are never reset; promoting an existing non-admin account also requires the configured password to match that account. In Development only, startup also ensures three approved demo artists, five tracks with locally generated synthetic WAV audio, a demo listener, and three dedications. Demo accounts have no password and are content fixtures, not sign-in accounts. Generated audio stays under the ignored `PrivateUploads` directory. Notifications are not seeded yet because the notification data model has not been implemented.
