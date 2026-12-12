using System;

namespace CabiNet.Presentation.Infrastructure
{
    /// <summary>
    /// Demande de navigation émise par un écran vers un autre module
    /// (ex. « ouvrir le suivi de ce patient »). Le tableau de bord vérifie
    /// la permission cible avant d'ouvrir le module.
    /// </summary>
    public sealed class ModuleNavigationEventArgs : EventArgs
    {
        public ModuleNavigationEventArgs(string permissionCode, object parameter)
        {
            PermissionCode = permissionCode;
            Parameter = parameter;
        }

        public string PermissionCode { get; private set; }
        public object Parameter { get; private set; }
    }

    /// <summary>Écran capable de demander l'ouverture d'un autre module.</summary>
    public interface INavigatingModule
    {
        event EventHandler<ModuleNavigationEventArgs> NavigationRequested;
    }

    /// <summary>Écran qui accepte un paramètre à l'ouverture (ex. identifiant patient).</summary>
    public interface IParameterizedModule
    {
        void ApplyParameter(object parameter);
    }
}
