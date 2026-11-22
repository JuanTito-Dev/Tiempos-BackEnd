using System.Text;
using System.Text.RegularExpressions;
using DotnetBadWordDetector;
using LosTiempos.Application.IServices;

namespace LosTiempos.Infrastructure.Services
{
    public sealed class ChatModerationService : IChatModerationService
    {
        private static readonly Regex WordPattern = new(@"[\p{L}\p{N}]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private readonly ProfanityDetector? _detector;
        private readonly HashSet<string> _localWords;
        private readonly object _detectorLock = new();

        /// <param name="palabrasBloqueadas">Palabras extra prohibidas (Chat:BlockedWords en appsettings.json).</param>
        /// <param name="usarDetectorAutomatico">Usa el detector automático de malas palabras (Chat:UseAutomaticProfanityDetector).</param>
        public ChatModerationService(IEnumerable<string>? palabrasBloqueadas = null, bool usarDetectorAutomatico = true)
        {
            _localWords = new HashSet<string>(
                (palabrasBloqueadas ?? Enumerable.Empty<string>()).Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()),
                StringComparer.OrdinalIgnoreCase);

            _detector = usarDetectorAutomatico ? new ProfanityDetector(allLocales: true) : null;
        }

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
            if (_detector is null)
            {
                return false;
            }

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
