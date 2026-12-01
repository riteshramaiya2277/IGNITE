# IGNITE — Database Transfer & Sharing Guide

> **Purpose**: This guide explains how to package, transfer, and set up the IGNITE database and web application on **any other computer** (teammate, instructor, client, or evaluator).

---

## What to Send (The Package)

To transfer IGNITE to another machine, simply compress the entire repository folder (`IGNITE/`) into a `.zip` archive.

The critical database assets included in the project are:
- `Setup-Database.bat` & `Setup-Database.ps1` (Automated 1-click database installer in repo root)
- `IGNITE\Database\ignite--DB.bak` (Complete 8.5MB SQL Server backup containing all 23 tables, 40 stored procedures, and demo data)
- `IGNITE\Database\Ignite--DB.mdf` & `Ignite--DB.ldf` (Physical LocalDB data & transaction log files)
- `IGNITE\Database\AllStoredProcedures.sql` & SQL migration scripts

---

## 3 Ways for the Recipient to Set Up the Database

### Method 1: 1-Click Automated Setup (Recommended & Fastest)

1. Extract the `.zip` archive on the new computer.
2. Double-click **`Setup-Database.bat`** (or right-click `Setup-Database.ps1` -> *Run with PowerShell*).
3. The script automatically:
   - Detects active SQL Server instances (`(localdb)\MSSQLLocalDB`, `(localdb)\ProjectModels`, `.\SQLEXPRESS`, or `localhost`).
   - Restores the database `[ignite--DB]` from `ignite--DB.bak`.
   - Verifies the 23 tables and user accounts.
   - Displays the connection string matching their machine.
4. Double-click **`Run-IGNITE.bat`** to start the app, or open **`IGNITE.slnx`** in Visual Studio!

---

### Method 2: Manual Restore in SQL Server Management Studio (SSMS)

If the recipient prefers using SSMS:
1. Open **SQL Server Management Studio (SSMS)** and connect to their SQL Server instance (e.g., `(localdb)\MSSQLLocalDB` or `.\SQLEXPRESS`).
2. Right-click **Databases** -> Click **Restore Database...**
3. Select **Device** -> Click the `...` button -> Click **Add**.
4. Browse to: `IGNITE\Database\ignite--DB.bak` and click **OK**.
5. Ensure the Destination Database is named **`ignite--DB`**.
6. (Optional) In the **Files** tab, check *"Relocate all files to folder"* if restoring to standard SQL data directories.
7. Click **OK** to complete the restore.

---

### Method 3: Visual Studio Auto-Attach (`AttachDbFilename`)

If the recipient has Visual Studio installed and wants zero manual SQL Server steps:
Open `IGNITE\Web.config` and use this connection string format:

```xml
<connectionStrings>
  <add name="IGNITEConnection"
       connectionString="Data Source=(localdb)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Ignite--DB.mdf;Initial Catalog=ignite--DB;Integrated Security=True;MultipleActiveResultSets=True"
       providerName="System.Data.SqlClient" />
</connectionStrings>
```

> **Note**: For `|DataDirectory|` to resolve in Web Forms, move `Ignite--DB.mdf` and `Ignite--DB.ldf` into an `App_Data` folder or use the absolute path to `IGNITE\Database\Ignite--DB.mdf`.

---

## Configuring `Web.config` for Different SQL Servers

Different computers have different SQL Server installations. The recipient only needs to verify the `Data Source` in `IGNITE\Web.config`:

| Their SQL Server Setup | `Data Source` in `Web.config` |
|---|---|
| **Visual Studio Default** | `Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=ignite--DB;Integrated Security=True;MultipleActiveResultSets=True` |
| **Visual Studio SSDT** | `Data Source=(localdb)\ProjectModels;Initial Catalog=ignite--DB;Integrated Security=True;MultipleActiveResultSets=True` |
| **SQL Server Express** | `Data Source=.\SQLEXPRESS;Initial Catalog=ignite--DB;Integrated Security=True;MultipleActiveResultSets=True` |
| **Full SQL Server (Standard/Dev)** | `Data Source=localhost;Initial Catalog=ignite--DB;Integrated Security=True;MultipleActiveResultSets=True` |

---

## Default Demo Accounts

After restoring the database, the recipient can sign in immediately using these seeded accounts:

| Role | Email | Password | Portal |
|---|---|---|---|
| **Student (Primary)** | `riteshramaiya2277@gmail.com` | `11111111` | Student Portal (`/Student/Dashboard.aspx`) |
| **Student (Secondary)** | `student@ignite.com` | `Student@123` | Student Portal (`/Student/Dashboard.aspx`) |
| **Management (Admin)** | `admin@ignite.com` | `Admin@123` | Management Portal (`/Admin/Overview.aspx`) |

---

## Troubleshooting Common Issues

1. **`Cannot open database "ignite--DB"`**:
   Run `Setup-Database.bat` or verify the database exists in SSMS. Check that `Initial Catalog=ignite--DB` matches the restored database name.
2. **`The database is currently in use`**:
   Close any open table queries in SSMS or run:
   ```sql
   ALTER DATABASE [ignite--DB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
   ALTER DATABASE [ignite--DB] SET MULTI_USER;
   ```
3. **LocalDB not starting**:
   Open a terminal and run `sqllocaldb start MSSQLLocalDB` or `sqllocaldb start ProjectModels`.

