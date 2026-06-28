using System;
using System.Collections.Generic;
using System.Globalization;

namespace DockerBosun.Core.Configuration
{
    /// <summary>Builds a <see cref="NodeIdentity"/> from an environment snapshot. Pure — no I/O.</summary>
    public static class NodeIdentityLoader
    {
        public static NodeIdentity Load(IReadOnlyDictionary<string, string?> env)
        {
            return new NodeIdentity
            {
                NodeId = Required(env, "BOSUN_NODE_ID"),
                Priority = RequiredInt(env, "BOSUN_PRIORITY"),
                SharedToken = Required(env, "BOSUN_SHARED_TOKEN"),
                TelegramBotToken = Required(env, "BOSUN_TELEGRAM_BOT_TOKEN"),
                AllowedUserId = RequiredLong(env, "BOSUN_TELEGRAM_ALLOWED_USER_ID"),
                DockerBasePath = Required(env, "BOSUN_DOCKER_BASE_PATH"),
                RpcPort = Optional(env, "BOSUN_RPC_PORT", 9100)
            };
        }

        private static string Required(IReadOnlyDictionary<string, string?> env, string key)
        {
            if (!env.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Required environment variable '{key}' is missing or empty.");
            }

            return value;
        }

        private static int RequiredInt(IReadOnlyDictionary<string, string?> env, string key)
        {
            string value = Required(env, key);
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result))
            {
                throw new InvalidOperationException(
                    $"Environment variable '{key}' must be an integer but was '{value}'.");
            }

            return result;
        }

        private static long RequiredLong(IReadOnlyDictionary<string, string?> env, string key)
        {
            string value = Required(env, key);
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long result))
            {
                throw new InvalidOperationException(
                    $"Environment variable '{key}' must be an integer but was '{value}'.");
            }

            return result;
        }

        private static int Optional(IReadOnlyDictionary<string, string?> env, string key, int fallback)
        {
            if (!env.TryGetValue(key, out string? value) || string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result))
            {
                throw new InvalidOperationException(
                    $"Environment variable '{key}' must be an integer but was '{value}'.");
            }

            return result;
        }
    }
}
