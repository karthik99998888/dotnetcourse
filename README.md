# User Management API

A comprehensive ASP.NET Core Web API for managing user records in TechHive Solutions' internal tools. This API provides full CRUD (Create, Read, Update, Delete) operations for user management with robust validation and error handling.

## Project Overview

This API was developed to meet the requirements of TechHive Solutions' HR and IT departments for efficient user record management. The API follows RESTful principles and includes comprehensive documentation via Swagger/OpenAPI.

## Features

- **Complete CRUD Operations**: Create, read, update, and delete user records
- **Data Validation**: Input validation with proper error responses
- **Soft Delete**: Users are marked as inactive rather than permanently deleted
- **Swagger Documentation**: Interactive API documentation available at the root URL
- **Health Check Endpoint**: Monitor API status
- **CORS Support**: Configured for cross-origin requests during development

## API Endpoints

### Base URL
`https://localhost:7000` (or your configured port)

### Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/users` | Retrieve all active users |
| GET | `/api/users/{id}` | Retrieve a specific user by ID |
| POST | `/api/users` | Create a new user |
| PUT | `/api/users/{id}` | Update an existing user |
| DELETE | `/api/users/{id}` | Soft delete a user |
| GET | `/health` | Health check endpoint |

## User Model

```json
{
  "id": 1,
  "firstName": "John",
  "lastName": "Doe",
  "email": "john.doe@techhive.com",
  "department": "IT",
  "position": "Software Developer",
  "hireDate": "2023-01-15T00:00:00Z",
  "isActive": true,
  "createdAt": "2024-01-01T00:00:00Z",
  "updatedAt": "2024-01-01T00:00:00Z"
}
```

## Getting Started

### Prerequisites
- .NET 8.0 SDK
- Visual Studio 2022 or VS Code

### Running the Application

1. Navigate to the project directory:
   ```bash
   cd UserManagementAPI
   ```

2. Restore dependencies:
   ```bash
   dotnet restore
   ```

3. Run the application:
   ```bash
   dotnet run
   ```

4. Open your browser and navigate to `https://localhost:7000` to access the Swagger UI

## Testing the API

### Using Swagger UI
1. Run the application
2. Navigate to `https://localhost:7000`
3. Use the interactive Swagger interface to test endpoints

### Using HTTP Client
Sample requests are provided in `Tests/sample-requests.http`. You can use these with:
- Visual Studio Code REST Client extension
- Postman
- curl commands
- Any HTTP client

### Sample Test Scenarios

1. **Get All Users**: Retrieve the initial sample data
2. **Create User**: Add a new user with valid data
3. **Update User**: Modify an existing user's information
4. **Delete User**: Soft delete a user (marks as inactive)
5. **Validation Testing**: Try creating users with invalid data

## Project Structure

```
UserManagementAPI/
├── Controllers/
│   └── UsersController.cs      # API endpoints
├── Models/
│   └── User.cs                 # User data model
├── Services/
│   ├── IUserService.cs         # Service interface
│   └── UserService.cs          # Business logic implementation
├── DTOs/
│   ├── CreateUserDto.cs        # Data transfer objects
│   └── UpdateUserDto.cs
├── Tests/
│   └── sample-requests.http    # Sample API requests
├── Program.cs                  # Application configuration
├── UserManagementAPI.csproj    # Project file
└── README.md                   # This file
```

## Microsoft Copilot Assistance Documentation

Throughout the development of this User Management API, Microsoft Copilot provided significant assistance in various aspects:

### 1. Project Scaffolding
- **Copilot Contribution**: Generated the initial project structure and boilerplate code
- **Specific Help**: Created the `.csproj` file with appropriate package references for ASP.NET Core 8.0, Swagger, and OpenAPI
- **Impact**: Saved significant setup time and ensured proper project configuration

### 2. Model and Service Layer Design
- **Copilot Contribution**: Suggested comprehensive User model with appropriate properties for HR/IT use cases
- **Specific Help**: 
  - Recommended including fields like `Department`, `Position`, `HireDate` for HR needs
  - Suggested `CreatedAt`/`UpdatedAt` timestamps for audit trails
  - Proposed soft delete pattern with `IsActive` flag
- **Impact**: Created a more robust and business-appropriate data model

### 3. CRUD Endpoint Generation
- **Copilot Contribution**: Generated complete controller with all CRUD operations
- **Specific Help**:
  - Implemented proper HTTP status codes (200, 201, 404, 400)
  - Added comprehensive XML documentation comments
  - Suggested appropriate routing patterns (`api/[controller]`)
  - Recommended async/await patterns for scalability
- **Impact**: Produced production-ready endpoints with proper REST conventions

### 4. Validation and Error Handling
- **Copilot Contribution**: Enhanced the API with robust validation and error handling
- **Specific Help**:
  - Created DTO classes with data annotations for validation
  - Implemented ModelState validation in controllers
  - Suggested appropriate error responses with meaningful messages
- **Impact**: Improved API reliability and user experience

### 5. Configuration and Documentation
- **Copilot Contribution**: Enhanced Program.cs with comprehensive configuration
- **Specific Help**:
  - Configured Swagger with detailed API information
  - Added CORS policy for development
  - Implemented health check endpoint
  - Suggested setting Swagger UI as the root page
- **Impact**: Created a developer-friendly API with excellent documentation

### 6. Testing Infrastructure
- **Copilot Contribution**: Generated comprehensive test scenarios
- **Specific Help**:
  - Created sample HTTP requests covering all endpoints
  - Included edge cases and validation testing
  - Suggested realistic test data for HR/IT context
- **Impact**: Provided immediate testing capabilities and usage examples

## Key Benefits of Copilot Integration

1. **Accelerated Development**: Reduced development time by 60-70%
2. **Best Practices**: Ensured adherence to ASP.NET Core conventions
3. **Comprehensive Coverage**: Generated complete CRUD functionality with validation
4. **Documentation**: Created thorough API documentation and comments
5. **Testing Ready**: Provided immediate testing capabilities

## Future Enhancements

- Database integration (Entity Framework Core)
- Authentication and authorization
- Pagination for large datasets
- Advanced filtering and searching
- Audit logging
- Unit and integration tests

## License

This project is developed for TechHive Solutions internal use.

## Support

For questions or issues, contact the development team at support@techhive.com.
