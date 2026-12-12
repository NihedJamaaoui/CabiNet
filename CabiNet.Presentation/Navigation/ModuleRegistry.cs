
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using CabiNet.Models;
using CabiNet.Models.Entities;
using CabiNet.Business.Services;
using CabiNet.Presentation.Infrastructure;

namespace CabiNet.Presentation.Navigation
{
    public sealed class RegisteredModule
    {
        public string PermissionCode { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Module { get; set; }
        public Type ControlType { get; set; }
    }

    public static class ModuleRegistry
    {
        private static List<RegisteredModule> _modules;

        public static IReadOnlyList<RegisteredModule> GetAll()
        {
            if (_modules == null)
                DiscoverModules();

            return _modules.AsReadOnly();
        }

        private static void DiscoverModules()
        {
            _modules = new List<RegisteredModule>();

            Assembly assembly = Assembly.GetExecutingAssembly();

            foreach (Type type in assembly.GetTypes())
            {
                if (type.IsAbstract || type.IsInterface)
                    continue;

                if (!typeof(UserControl).IsAssignableFrom(type))
                    continue;

                ModulePageAttribute attribute =
                    (ModulePageAttribute)Attribute.GetCustomAttribute(
                        type,
                        typeof(ModulePageAttribute));

                if (attribute == null)
                    continue;

                if (_modules.Any(m =>
                    string.Equals(
                        m.PermissionCode,
                        attribute.PermissionCode,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException(
                        "Deux écrans utilisent la même permission : " +
                        attribute.PermissionCode);
                }

                _modules.Add(new RegisteredModule
                {
                    PermissionCode = attribute.PermissionCode,
                    Title = attribute.Title,
                    Description = attribute.Description,
                    Module = attribute.Module,
                    ControlType = type
                });
            }
        }

        // SYNCHRONISATION DES PERMISSIONS AVEC SQL SERVER
        public static int SynchronizePermissions()
        {
            var permissions = GetAll()
                .Select(module => new Permission
                {
                    Code = module.PermissionCode,
                    Name = module.Title,
                    Module = module.Module,
                    Description = module.Description,
                    IsActive = true
                })
                .ToList();

            var service = new PermissionSynchronizationService();

            return service.Synchronize(permissions);
        }

        public static List<RegisteredModule> GetAuthorizedModules(
            UserSession session)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            return GetAll()
                .Where(module =>
                    session.HasPermission(module.PermissionCode))
                .OrderBy(module => module.Title)
                .ToList();
        }

        public static UserControl CreateControl(
            RegisteredModule module,
            UserSession session)
        {
            if (module == null)
                throw new ArgumentNullException("module");

            if (session == null)
                throw new ArgumentNullException("session");

            if (!session.HasPermission(module.PermissionCode))
                throw new UnauthorizedAccessException(
                    "Permission refusée : " + module.PermissionCode);

            Type type = module.ControlType;

            ConstructorInfo sessionConstructor =
                type.GetConstructor(new[] { typeof(UserSession) });

            if (sessionConstructor != null)
            {
                return (UserControl)sessionConstructor.Invoke(
                    new object[] { session });
            }

            ConstructorInfo userIdConstructor =
                type.GetConstructor(new[] { typeof(int) });

            if (userIdConstructor != null)
            {
                return (UserControl)userIdConstructor.Invoke(
                    new object[] { session.UserId });
            }

            ConstructorInfo emptyConstructor =
                type.GetConstructor(Type.EmptyTypes);

            if (emptyConstructor != null)
            {
                return (UserControl)emptyConstructor.Invoke(null);
            }

            throw new InvalidOperationException(
                "Le contrôle " + type.Name +
                " doit avoir un constructeur public sans paramètre, " +
                "avec UserSession ou avec int currentUserId.");
        }
    }
}
