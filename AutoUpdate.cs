using System;

namespace Cinnamon
{
    /// <summary>No longer does anything. Kept so that older mods carrying it still load.</summary>
    [AttributeUsage(AttributeTargets.Assembly)]
    public sealed class AutoUpdateAttribute : Attribute
    {
        public string RepoSlug { get; }
        public AutoUpdateAttribute(string repoSlug) { RepoSlug = repoSlug; }
    }
}
