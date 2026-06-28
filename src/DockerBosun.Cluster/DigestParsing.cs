namespace DockerBosun.Cluster
{
    /// <summary>Pure helpers to extract/normalize image digests. No I/O.</summary>
    public static class DigestParsing
    {
        /// <summary>From a RepoDigest like "repo@sha256:abc" returns "sha256:abc"; null if no "@".</summary>
        public static string? ExtractDigest(string? repoDigest)
        {
            if (string.IsNullOrWhiteSpace(repoDigest))
            {
                return null;
            }

            int at = repoDigest.IndexOf('@');
            if (at < 0 || at == repoDigest.Length - 1)
            {
                return null;
            }

            return NormalizeDigest(repoDigest.Substring(at + 1));
        }

        /// <summary>Trims and validates a "sha256:..." digest; null if not a sha digest.</summary>
        public static string? NormalizeDigest(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            string trimmed = raw.Trim();
            if (!trimmed.StartsWith("sha256:", System.StringComparison.Ordinal))
            {
                return null;
            }

            return trimmed;
        }
    }
}
