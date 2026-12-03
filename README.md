
# InsureHub - Insurance Management System

InsureHub is a full-stack insurance management web
application built using ASP.NET Core MVC, C#,
Entity Framework Core and Microsoft SQL Server.

The application provides a centralized platform
for managing customers, insurance plans, policies,
claims, premium payments and business analytics.

## Features

### Dashboard
- Dynamic business statistics
- Monthly premium collection charts
- Claim status visualization
- Recent business activity
- Upcoming policy expiration alerts

### Customer Management
- Register new customers
- View and update customer information
- Search customer records
- Activate and deactivate customers

### Insurance and Policy Management
- Browse insurance plans
- Create insurance policies
- Automatic premium calculation
- Unique policy number generation
- Policy activation and expiry tracking

### Claims Management
- Submit insurance claims
- Validate policy coverage
- Approve or reject claims
- Track claim status
- Prevent excessive claim approvals

### Payment Management
- Record simulated premium payments
- Calculate outstanding balances
- Prevent overpayments
- Generate unique transaction numbers
- Printable payment receipts

### Authentication and Authorization
- ASP.NET Core Identity
- Secure password hashing
- Role-Based Access Control (RBAC)
- Admin, Agent and Customer roles
- Customer-specific resource authorization
- CSRF protection
- HTTPS authentication

### Customer Portal
- Personalized customer dashboard
- View personal insurance policies
- Submit and track claims
- View payment history
- Access payment receipts

### Reports and Analytics
- Interactive Chart.js visualizations
- Date-based filtering
- CSV report export
- Premium collection analysis
- Customer registration statistics

### Account Settings
- Profile management
- Secure password changes
- Light and dark mode
- Persistent browser theme preferences

## Technology Stack

| Technology | Purpose |
|------------|---------|
| C# | Backend programming |
| .NET 10 | Application framework |
| ASP.NET Core MVC | Web architecture |
| Entity Framework Core | ORM |
| SQL Server Express | Database |
| ASP.NET Core Identity | Authentication |
| Razor | Dynamic views |
| HTML5 | Page structure |
| CSS3 | Styling |
| Bootstrap | Responsive interface |
| JavaScript | Frontend functionality |
| Chart.js | Data visualization |
| LINQ | Data querying |
| xUnit | Unit testing |
| Git and GitHub | Version control |

## Application Architecture

Browser
    |
ASP.NET Core MVC
    |
Controllers and ViewModels
    |
Business Logic and Services
    |
Entity Framework Core
    |
Microsoft SQL Server

## Database Entities

- Customers
- InsurancePlans
- Policies
- Claims
- Payments
- AspNetUsers
- AspNetRoles
- AspNetUserRoles

## User Roles

| Feature | Admin | Agent | Customer |
|---------|-------|-------|----------|
| Manage Customers | Yes | Yes | No |
| Create Policies | Yes | Yes | No |
| Activate Policies | Yes | No | No |
| Submit Claims | Yes | Yes | Own |
| Review Claims | Yes | No | No |
| Record Payments | Yes | Yes | No |
| View Reports | Yes | No | No |
| Manage Users | Yes | No | No |
| Customer Portal | No | No | Yes |
| Account Settings | Yes | Yes | Yes |

## Prerequisites

- .NET 10 SDK
- SQL Server Express
- Visual Studio Code or Visual Studio
- Entity Framework Core CLI
- Git

## Installation

Clone the repository:

    git clone https://github.com/YOUR-USERNAME/InsureHub.git

Navigate to the application:

    cd InsureHub/InsureHub

Restore dependencies:

    dotnet restore

Install Entity Framework CLI if required:

    dotnet tool install --global dotnet-ef --version "10.0.*"

Configure the SQL Server connection string in
appsettings.json or through local configuration.

Apply database migrations:

    dotnet ef database update

Configure local administrator credentials:

    dotnet user-secrets init
    dotnet user-secrets set "AdminAccount:Email" "admin@insurehub.local"
    dotnet user-secrets set "AdminAccount:Password" "YOUR-STRONG-PASSWORD"

Trust the development HTTPS certificate:

    dotnet dev-certs https --trust

Run the application:

    dotnet run --launch-profile https

Open the HTTPS localhost URL displayed in the terminal.

The demonstration insurance plans must be inserted
using the provided database seed script.

## Automated Testing

The project includes xUnit tests for the premium
calculation service, including valid calculations,
invalid inputs and decimal rounding.

From the repository root, execute:

    dotnet test InsureHub.Tests/InsureHub.Tests.csproj

## Security Features

- Password hashing using ASP.NET Core Identity
- Role-based authorization
- Customer resource ownership validation
- Anti-forgery token validation
- Server-side input validation
- Secure authentication cookies
- Database constraints and unique identifiers
- Transaction-based financial validation

## Project Screenshots


## Project Screenshots

### Login Page
![Login](screenshots/login.png)

### Admin Dashboard
![Dashboard](screenshots/dashboard.png)

### Customer Management
![Customers](screenshots/customers.png)

### Insurance Plans
![Insurance Plans](screenshots/insurance-plans.png)

### Policy Management
![Policies](screenshots/policies.png)

### Premium Calculator
![Calculator](screenshots/premium-calculator.png)

### Claims Management
![Claims](screenshots/claims.png)

### Payment Management
![Payments](screenshots/payments.png)

### Payment Receipt
![Receipt](screenshots/payment-receipt.png)

### User Management
![Users](screenshots/user-management.png)

### Customer Portal
![Customer Portal](screenshots/customer-portal.png)

### Reports and Analytics
![Reports](screenshots/reports.png)

### Account Settings
![Settings](screenshots/settings.png)

### Dark Mode
![Dark Mode](screenshots/dark-mode.png)


## Project Status

Educational and portfolio demonstration project.

Insurance pricing and payment processing are
simulated. This application is not intended for
production insurance operations or real financial
transactions.

## Future Enhancements

- Real payment gateway integration
- Email verification and password recovery
- Policy renewal management
- Email and SMS notifications
- Claim document uploads
- Comprehensive audit logging
- REST API integration
- Cloud deployment
- Additional automated integration tests

## Author

Sarthak Negi

MCA Student | Software Developer

GitHub: https://github.com/sarthaknegix
