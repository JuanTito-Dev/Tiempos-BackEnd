using System.Text;
using System.Text.RegularExpressions;
using DotnetBadWordDetector;
using LosTiempos.Application.IServices;
using LosTiempos.Domain.TiposDatos;

namespace LosTiempos.Infrastructure.Services
{
    public sealed class ChatModerationService : IChatModerationService
    {
        private static readonly Regex WordPattern = new(@"[\p{L}\p{N}]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private readonly ProfanityDetector _detector = new(allLocales: true);
        private readonly HashSet<string> _localWords = new(PalabrasModeracionType.Locales, StringComparer.OrdinalIgnoreCase);
        private readonly object _detectorLock = new();

        public bool ContienePalabrasNoPermitidas(string mensaje)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
            {
                return false;
            }

            var normalizedMessage = mensaje.Normalize(NormalizationForm.FormKC);
            if (ContienePalabraLocal(normalizedMessage))
            {
                return true;
            }

            // PredictionEngine de ML.NET no es thread-safe; protegemos la instancia compartida.
            lock (_detectorLock)
            {
                return _detector.IsPhraseProfane(normalizedMessage);
            }
        }

        private bool ContienePalabraLocal(string mensaje)
        {
            foreach (Match match in WordPattern.Matches(mensaje))
            {
                if (_localWords.Contains(match.Value))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
