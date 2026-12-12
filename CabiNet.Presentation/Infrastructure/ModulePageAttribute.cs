
using System;

namespace CabiNet.Presentation.Infrastructure
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class ModulePageAttribute : Attribute
    {
        public string PermissionCode { get; private set; }
        public string Title { get; private set; }
        public string Description { get; private set; }
        public string Module { get; private set; }

        public ModulePageAttribute(
            string permissionCode,
            string title,
            string description = "",
            string module = "")
        {
            if (string.IsNullOrWhiteSpace(permissionCode))
                throw new ArgumentException("Permission invalide.");

            if (string.IsNullOrWhiteSpace(title))
                throw new ArgumentException("Titre invalide.");

            PermissionCode = permissionCode.Trim();
            Title = title.Trim();
            Description = description ?? "";

            // Si le module n'est pas précisé,
            // on utilise le préfixe du code de permission.
            if (!string.IsNullOrWhiteSpace(module))
            {
                Module = module.Trim();
            }
            else
            {
                string prefix = PermissionCode.Split('.')[0];
                Module = prefix.Replace("_", " ");
            }
        }
    }
}
