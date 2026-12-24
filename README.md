# PharmaTrack 
### Pharmacy Inventory & Sales Management System

PharmaTrack is a web-based pharmacy management system developed using ASP.NET Core. It helps medical stores manage medicines, inventory, suppliers, purchases, sales, and stock expiry through a centralized platform.

The system provides separate access for Pharmacists and Cashiers, helping organize daily pharmacy operations and improve inventory management.

## Features

- **Authentication & Authorization:** Secure login and role-based access for Pharmacists and Cashiers.
- **Medicine Management:** Add, update, view, and manage medicine records.
- **Inventory Management:** Track medicine batches, available quantities, and reorder levels.
- **Expiry Monitoring:** Monitor medicine expiry dates and identify stock requiring attention.
- **Supplier Management:** Maintain supplier information.
- **Purchase Management:** Record medicine purchases and update inventory.
- **Sales Management:** Process sales and maintain sales records.
- **Shopping Cart:** Add items to a sale before completing the transaction.
- **Sales History:** View previous sales records.
- **Stock Alerts:** Identify low-stock and medicines approaching expiry.
- **Dashboard:** View important pharmacy information in one place.

##  Technologies Used

| Category | Technologies |
|---|---|
| Backend | C#, ASP.NET Core MVC |
| Frontend | HTML, CSS, JavaScript, Bootstrap |
| Database | Microsoft SQL Server |
| Data Access | Dapper, Entity Framework Core |
| Authentication | ASP.NET Core Identity |
| Caching | Redis, In-Memory Cache |
| Real-time Communication | SignalR |
| Development Tools | Visual Studio, SQL Server Management Studio |
| Deployment | Microsoft Azure App Service, Azure SQL Database |

## Architecture

The project follows a layered structure to separate responsibilities and make the application easier to maintain.

- **Controllers:** Handle incoming requests and application flow.
- **Repositories:** Manage database operations.
- **Services:** Handle application/business logic.
- **Models:** Represent application entities.
- **ViewModels:** Transfer data between controllers and views.
- **Views:** Provide the user interface.

##  User Roles

**Pharmacist**
- Manage medicines and categories.
- Manage suppliers and purchases.
- Monitor stock levels and expiry alerts.
- View sales and inventory information.

**Cashier**
- Process customer sales.
- Manage the sales cart.
- View sales history.

## 🚀 Live Demo

[Open PharmaTrack](https://pharmatrack20261223045227-hdazhwhgbggvc2dv.uaenorth-01.azurewebsites.net/)

##  Running Locally

1. Clone the repository:

   ```bash
   git clone (https://github.com/zarqatanveer/Pharma-Track)
   ```

2. Open the solution in Visual Studio.

3. Configure your SQL Server connection string in your local configuration.

4. Configure Redis if you want to use Redis caching. The application also supports in-memory distributed caching when Redis is not configured.

5. Apply the required database migrations or set up the database.

6. Run the application from Visual Studio.

## 👩‍💻 Developer

Developed as an individual Software Engineering project.

**PharmaTrack — Making Pharmacy Management Simpler.**
