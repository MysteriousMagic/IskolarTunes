# IskolarTunes

## Database and host configuration

The application requires a SQL Server connection string named `DefaultConnection`. It is intentionally not stored in `appsettings.json`, because the SQL Server instance and credentials vary by environment. SSMS 22 can be used to manage the database, but the application itself also needs direct connection details for the same SQL Server instance.

For local development, store the connection string in .NET User Secrets (do not commit it):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=<YOUR_SQL_SERVER_INSTANCE>;Database=IskolarTunesDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

Replace `<YOUR_SQL_SERVER_INSTANCE>` with the server name shown in SSMS, including the instance name if applicable. `TrustServerCertificate=True` is intended only for local development. For deployment, configure `ConnectionStrings__DefaultConnection` through the hosting provider's secret/environment-variable settings and use the SQL Server TLS configuration appropriate for that environment.

`AllowedHosts` defaults to `localhost;127.0.0.1`. Set it to the real host name(s) for each deployed environment using the `AllowedHosts` configuration value. Do not use `*` in production unless accepting arbitrary host headers is intentional.
