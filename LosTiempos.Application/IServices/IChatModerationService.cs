namespace LosTiempos.Application.IServices
{
    public interface IChatModerationService
    {
        bool ContienePalabrasNoPermitidas(string mensaje);
    }
}
