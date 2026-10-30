namespace LosTiempos.Application.IServices
{
    public interface IChatUserBlockService
    {
        bool IsBlocked(string username);
        bool TryBlock(string username);
        bool TryUnblock(string username);
        IReadOnlyCollection<string> GetBlockedUsers();
        void Clear();
    }
}
