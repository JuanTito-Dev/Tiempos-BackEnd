using LosTiempos.Application.IServices;

namespace LosTiempos.Infrastructure.Services
{
    public sealed class ChatUserBlockService : IChatUserBlockService
    {
        private readonly object _sync = new();
        private readonly HashSet<string> _blockedUsers = new(StringComparer.OrdinalIgnoreCase);

        public bool IsBlocked(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return false;
            }

            lock (_sync)
            {
                return _blockedUsers.Contains(username.Trim());
            }
        }

        public bool TryBlock(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return false;
            }

            lock (_sync)
            {
                return _blockedUsers.Add(username.Trim());
            }
        }

        public bool TryUnblock(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return false;
            }

            lock (_sync)
            {
                return _blockedUsers.Remove(username.Trim());
            }
        }

        public IReadOnlyCollection<string> GetBlockedUsers()
        {
            lock (_sync)
            {
                return _blockedUsers.OrderBy(username => username, StringComparer.OrdinalIgnoreCase).ToArray();
            }
        }

        public void Clear()
        {
            lock (_sync)
            {
                _blockedUsers.Clear();
            }
        }
    }
}
