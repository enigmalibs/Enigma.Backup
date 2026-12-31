using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Enigma.Backup.Core.Encryption;

/// <summary>What the encryption needs to know about a password.</summary>
internal static class StringExtensions
{
    extension(string password)
    {
        /// <summary>
        /// The same characters as other systems write them: composed (NFC), then decomposed (NFD), without the
        /// form the text already has. A text of plain ASCII has none.
        /// </summary>
        /// <remarks>
        /// An <c>é</c> is one code point on most keyboards and an <c>e</c> with an accent after it on others. They
        /// look alike and are not the same bytes, so they do not make the same key.
        /// </remarks>
        public IReadOnlyList<string> OtherUnicodeForms
        {
            get
            {
                try
                {
                    return
                    [
                        .. new[] { password.Normalize(NormalizationForm.FormC), password.Normalize(NormalizationForm.FormD) }
                            .Where(form => !string.Equals(form, password, StringComparison.Ordinal))
                            .Distinct(StringComparer.Ordinal),
                    ];
                }
                catch (ArgumentException)
                {
                    // Not valid Unicode, so it has no other form.
                    return [];
                }
            }
        }
    }
}
