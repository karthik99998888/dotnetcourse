using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.DTOs;
using UserManagementAPI.Models;
using UserManagementAPI.Services;

namespace UserManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(IUserService userService, ILogger<UsersController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        /// <summary>
        /// Get all users
        /// </summary>
        /// <returns>List of all active users</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetAllUsers()
        {
            try
            {
                _logger.LogInformation("Retrieving all users");
                var users = await _userService.GetAllUsersAsync();
                _logger.LogInformation("Successfully retrieved {Count} users", users.Count());
                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving all users");
                throw; // Let middleware handle the exception
            }
        }

        /// <summary>
        /// Get a specific user by ID
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>User details if found</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUser(int id)
        {
            try
            {
                if (id <= 0)
                {
                    _logger.LogWarning("Invalid user ID provided: {Id}", id);
                    return BadRequest("User ID must be a positive integer");
                }

                _logger.LogInformation("Retrieving user with ID: {Id}", id);
                var user = await _userService.GetUserByIdAsync(id);
                
                if (user == null)
                {
                    _logger.LogWarning("User with ID {Id} not found", id);
                    return NotFound($"User with ID {id} not found");
                }

                _logger.LogInformation("Successfully retrieved user with ID: {Id}", id);
                return Ok(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving user with ID: {Id}", id);
                throw; // Let middleware handle the exception
            }
        }

        /// <summary>
        /// Create a new user
        /// </summary>
        /// <param name="createUserDto">User details</param>
        /// <returns>Created user with assigned ID</returns>
        [HttpPost]
        public async Task<ActionResult<User>> CreateUser([FromBody] CreateUserDto createUserDto)
        {
            try
            {
                if (createUserDto == null)
                {
                    _logger.LogWarning("Null user data provided for creation");
                    return BadRequest("User data is required");
                }

                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for user creation: {Errors}", 
                        string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                    return BadRequest(ModelState);
                }

                // Map DTO to User model
                var user = new User
                {
                    FirstName = createUserDto.FirstName.Trim(),
                    LastName = createUserDto.LastName.Trim(),
                    Email = createUserDto.Email.Trim().ToLowerInvariant(),
                    Department = createUserDto.Department.Trim(),
                    Position = createUserDto.Position.Trim(),
                    HireDate = createUserDto.HireDate
                };

                _logger.LogInformation("Creating new user with email: {Email}", user.Email);
                var createdUser = await _userService.CreateUserAsync(user);
                _logger.LogInformation("Successfully created user with ID: {Id}", createdUser.Id);
                
                return CreatedAtAction(nameof(GetUser), new { id = createdUser.Id }, createdUser);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating user");
                throw; // Let middleware handle the exception
            }
        }

        /// <summary>
        /// Update an existing user
        /// </summary>
        /// <param name="id">User ID to update</param>
        /// <param name="updateUserDto">Updated user details</param>
        /// <returns>Updated user details</returns>
        [HttpPut("{id}")]
        public async Task<ActionResult<User>> UpdateUser(int id, [FromBody] UpdateUserDto updateUserDto)
        {
            try
            {
                if (id <= 0)
                {
                    _logger.LogWarning("Invalid user ID provided for update: {Id}", id);
                    return BadRequest("User ID must be a positive integer");
                }

                if (updateUserDto == null)
                {
                    _logger.LogWarning("Null user data provided for update of ID: {Id}", id);
                    return BadRequest("User data is required");
                }

                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for user update ID {Id}: {Errors}", id,
                        string.Join(", ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                    return BadRequest(ModelState);
                }

                // Map DTO to User model
                var user = new User
                {
                    FirstName = updateUserDto.FirstName.Trim(),
                    LastName = updateUserDto.LastName.Trim(),
                    Email = updateUserDto.Email.Trim().ToLowerInvariant(),
                    Department = updateUserDto.Department.Trim(),
                    Position = updateUserDto.Position.Trim(),
                    HireDate = updateUserDto.HireDate,
                    IsActive = updateUserDto.IsActive
                };

                _logger.LogInformation("Updating user with ID: {Id}", id);
                var updatedUser = await _userService.UpdateUserAsync(id, user);
                
                if (updatedUser == null)
                {
                    _logger.LogWarning("User with ID {Id} not found for update", id);
                    return NotFound($"User with ID {id} not found");
                }

                _logger.LogInformation("Successfully updated user with ID: {Id}", id);
                return Ok(updatedUser);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating user with ID: {Id}", id);
                throw; // Let middleware handle the exception
            }
        }

        /// <summary>
        /// Delete a user (soft delete)
        /// </summary>
        /// <param name="id">User ID to delete</param>
        /// <returns>Success status</returns>
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteUser(int id)
        {
            try
            {
                if (id <= 0)
                {
                    _logger.LogWarning("Invalid user ID provided for deletion: {Id}", id);
                    return BadRequest("User ID must be a positive integer");
                }

                _logger.LogInformation("Deleting user with ID: {Id}", id);
                var result = await _userService.DeleteUserAsync(id);
                
                if (!result)
                {
                    _logger.LogWarning("User with ID {Id} not found for deletion", id);
                    return NotFound($"User with ID {id} not found");
                }

                _logger.LogInformation("Successfully deleted user with ID: {Id}", id);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting user with ID: {Id}", id);
                throw; // Let middleware handle the exception
            }
        }
    }
}
