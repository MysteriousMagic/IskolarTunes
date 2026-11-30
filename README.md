# IskolarTunes

## Database and host configuration

The application requires a SQL Server connection string named `DefaultConnection`. It is intentionally not stored in `appsettings.json`, because the SQL Server instance and credentials vary by environment. SSMS 22 can be used to manage the database, but the application itself also needs direct connection details for the same SQL Server instance.

For local development, store the connection string in .NET User Secrets (do not commit it):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=<YOUR_SQL_SERVER_INSTANCE>;Database=IskolarTunesDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

Replace `<YOUR_SQL_SERVER_INSTANCE>` with the server name shown in SSMS, including the instance name if applicable. `TrustServerCertificate=True` is intended only for local development. For deployment, configure `ConnectionStrings__DefaultConnection` through the hosting provider's secret/environment-variable settings and use the SQL Server TLS configuration appropriate for that environment.

`AllowedHosts` defaults to `localhost;127.0.0.1`. Set it to the real host name(s) for each deployed environment using the `AllowedHosts` configuration value. Do not use `*` in production unless accepting arbitrary host headers is intentional.

## External sign-in

Google, Microsoft, and GitHub sign-in are enabled only when both credentials for that provider are configured. Store credentials in User Secrets locally (never in `appsettings.json` or source control):

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "<GOOGLE_CLIENT_ID>"
dotnet user-secrets set "Authentication:Google:ClientSecret" "<GOOGLE_CLIENT_SECRET>"
dotnet user-secrets set "Authentication:Microsoft:ClientId" "<MICROSOFT_CLIENT_ID>"
dotnet user-secrets set "Authentication:Microsoft:ClientSecret" "<MICROSOFT_CLIENT_SECRET>"
dotnet user-secrets set "Authentication:GitHub:ClientId" "<GITHUB_CLIENT_ID>"
dotnet user-secrets set "Authentication:GitHub:ClientSecret" "<GITHUB_CLIENT_SECRET>"
```

Register each provider's callback URL using the application's HTTPS origin and its path: `/signin-google`, `/signin-microsoft`, or `/signin-github`. GitHub requests `read:user` and `user:email` to obtain a verified email. External sign-up creates a Listener account; artist sign-in accepts only an external login already linked to an Artist account, while artist registration remains password-based. Link or remove providers in Settings > Security > Manage; removing the sole sign-in method is refused until a password is set.
