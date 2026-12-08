# Customer Registry

Open-source (MIT) ASP.NET Core 8 web app to keep track of customers, their RDP connection details,
active/inactive modules, AMC contracts, hosting type (InHouse / CAMS VPS) and contacts.

## Features
- Customers with hosting type (InHouse / CAMS VPS), status, address, notes
- Multiple RDP connections per customer (host, port, domain/user, **encrypted password**, notes)
- One-click `.rdp` file download (no password embedded) and "Reveal password" (auto-hides after 15 s)
- Module master list; assign/activate/deactivate modules per customer
- AMC history per customer; dashboard lists expired / expiring (60 days) AMCs
- Multiple contacts per customer with a primary contact
- Login with roles (Admin / User); no public registration
- Audit log of password reveals, .rdp downloads and RDP changes

## Run
1. Install the .NET 8 SDK and have a SQL Server instance available.
2. Edit `appsettings.json`: connection string, `Seed:AdminEmail`, `Seed:AdminPassword`
   (better: set `Seed__AdminPassword` as an environment variable). Admin is created only when no users exist.
3. Create the first migration (once):
   ```
   dotnet tool install --global dotnet-ef
   dotnet ef migrations add InitialCreate
   ```
4. `dotnet run` — the database is created/migrated automatically on startup. Log in and change the seed password.

## Security notes (important - this app stores access credentials)
- Serve **only over HTTPS**, ideally behind VPN / IP allow-list. Do not expose it to the open internet.
- Passwords are encrypted with ASP.NET Core Data Protection. The key ring is stored in `./keys`
  (or `DataProtection:KeyPath`). **Back it up and protect it** - without it stored passwords cannot be decrypted,
  and anyone with both DB + keys can read them. Do not commit `keys/`.
- Use a dedicated least-privilege SQL login; consider SQL Server TDE and encrypted backups.
- Where possible prefer per-user/jump-host credentials over shared passwords.

## Ideas to extend
CSV/Excel export, e-mail alerts for AMC expiry, per-customer file attachments, role for read-only users.
