using System.Collections.Concurrent;
using UserManagementAPI.Models;

namespace UserManagementAPI.Services
{
    public class UserService : IUserService
    {
        private readonly ConcurrentDictionary<int, User> _users;
        private int _nextId = 1;
        private readonly object _lockObject = new object();

        public UserService()
        {
            // Initialize with thread-safe collection and sample data
            _users = new ConcurrentDictionary<int, User>();
            
            var user1 = new User
            {
                Id = _nextId++,
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@techhive.com",
                Department = "IT",
                Position = "Software Developer",
                HireDate = new DateTime(2023, 1, 15),
                IsActive = true
            };
            _users.TryAdd(user1.Id, user1);

            var user2 = new User
            {
                Id = _nextId++,
                FirstName = "Jane",
                LastName = "Smith",
                Email = "jane.smith@techhive.com",
                Department = "HR",
                Position = "HR Manager",
                HireDate = new DateTime(2022, 8, 10),
                IsActive = true
            };
            _users.TryAdd(user2.Id, user2);
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            try
            {
                var activeUsers = _users.Values.Where(u => u.IsActive).ToList();
                return await Task.FromResult(activeUsers);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Error retrieving users", ex);
            }
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            try
            {
                if (id <= 0)
                    return null;

                _users.TryGetValue(id, out var user);
                return await Task.FromResult(user?.IsActive == true ? user : null);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error retrieving user with ID {id}", ex);
            }
        }

        public async Task<User> CreateUserAsync(User user)
        {
            try
            {
                if (user == null)
                    throw new ArgumentNullException(nameof(user), "User cannot be null");

                // Check for duplicate email
                if (await EmailExistsAsync(user.Email))
                    throw new InvalidOperationException($"A user with email '{user.Email}' already exists");

                // Validate hire date
                if (user.HireDate > DateTime.UtcNow)
                    throw new ArgumentException("Hire date cannot be in the future");

                lock (_lockObject)
                {
                    user.Id = _nextId++;
                }

                user.CreatedAt = DateTime.UtcNow;
                user.UpdatedAt = DateTime.UtcNow;
                user.IsActive = true;

                if (!_users.TryAdd(user.Id, user))
                    throw new InvalidOperationException("Failed to create user");

                return await Task.FromResult(user);
            }
            catch (Exception ex) when (!(ex is ArgumentNullException || ex is ArgumentException || ex is InvalidOperationException))
            {
                throw new InvalidOperationException("Error creating user", ex);
            }
        }

        public async Task<User?> UpdateUserAsync(int id, User user)
        {
            try
            {
                if (id <= 0)
                    return null;

                if (user == null)
                    throw new ArgumentNullException(nameof(user), "User cannot be null");

                if (!_users.TryGetValue(id, out var existingUser) || !existingUser.IsActive)
                    return null;

                // Check for duplicate email (excluding current user)
                if (await EmailExistsAsync(user.Email, id))
                    throw new InvalidOperationException($"A user with email '{user.Email}' already exists");

                // Validate hire date
                if (user.HireDate > DateTime.UtcNow)
                    throw new ArgumentException("Hire date cannot be in the future");

                existingUser.FirstName = user.FirstName;
                existingUser.LastName = user.LastName;
                existingUser.Email = user.Email;
                existingUser.Department = user.Department;
                existingUser.Position = user.Position;
                existingUser.HireDate = user.HireDate;
                existingUser.IsActive = user.IsActive;
                existingUser.UpdatedAt = DateTime.UtcNow;

                return await Task.FromResult(existingUser);
            }
            catch (Exception ex) when (!(ex is ArgumentNullException || ex is ArgumentException || ex is InvalidOperationException))
            {
                throw new InvalidOperationException($"Error updating user with ID {id}", ex);
            }
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            try
            {
                if (id <= 0)
                    return false;

                if (!_users.TryGetValue(id, out var user) || !user.IsActive)
                    return false;

                // Soft delete - mark as inactive
                user.IsActive = false;
                user.UpdatedAt = DateTime.UtcNow;
                return await Task.FromResult(true);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error deleting user with ID {id}", ex);
            }
        }

        private async Task<bool> EmailExistsAsync(string email, int excludeUserId = 0)
        {
            try
            {
                var emailExists = _users.Values
                    .Any(u => u.IsActive && 
                             u.Id != excludeUserId && 
                             string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
                
                return await Task.FromResult(emailExists);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Error checking email existence", ex);
            }
        }
    }
}
