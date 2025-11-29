using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UserManagementAPI.Models;

namespace UserManagementAPI.Repositories
{
    public class InMemoryUserRepository : IUserRepository
    {
        private readonly ConcurrentDictionary<Guid, User> _store = new();

        public Task<User> CreateAsync(User user)
        {
            user.Id = user.Id == Guid.Empty ? Guid.NewGuid() : user.Id;
            user.CreatedAt = DateTime.UtcNow;
            _store[user.Id] = user;
            return Task.FromResult(user);
        }

        public Task<bool> DeleteAsync(Guid id)
        {
            return Task.FromResult(_store.TryRemove(id, out _));
        }

        public Task<IReadOnlyCollection<User>> GetAllAsync()
        {
            var snapshot = _store.Values.ToArray();
            return Task.FromResult<IReadOnlyCollection<User>>(snapshot);
        }

        public Task<User?> GetByIdAsync(Guid id)
        {
            _store.TryGetValue(id, out var user);
            return Task.FromResult(user);
        }

        public Task<bool> UpdateAsync(User user)
        {
            var existed = _store.ContainsKey(user.Id);
            _store.AddOrUpdate(user.Id,
                user,
                (key, existing) =>
                {
                    existing.FirstName = user.FirstName;
                    existing.LastName = user.LastName;
                    existing.Email = user.Email;
                    return existing;
                });
            return Task.FromResult(existed);
        }
    }
}
