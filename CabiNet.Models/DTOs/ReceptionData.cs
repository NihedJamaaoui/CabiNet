using System;
using System.Collections.Generic;

namespace CabiNet.Models.DTOs
{
    // =====================================================================
    // DTOs DE L'ESPACE SECRÉTARIAT MÉDICAL
    // Objets de lecture utilisés par l'interface : aucune logique métier.
    // =====================================================================

    /// <summary>Médecin proposé dans les listes déroulantes du secrétariat.</summary>
    public class DoctorOption
    {
        public int DoctorId { get; set; }
        public string FullName { get; set; }
        public string SpecialtyName { get; set; }
        public bool IsAvailable { get; set; }

        public string DisplayName
        {
            get
            {
                string name = "Dr " + (FullName ?? "").Trim();
                if (!string.IsNullOrWhiteSpace(SpecialtyName))
                    name += " — " + SpecialtyName;
                if (!IsAvailable)
                    name += " (indisponible)";
                return name;
            }
        }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    /// <summary>Créneau horaire calculé par le moteur de disponibilités.</summary>
    public class TimeSlot
    {
        public const string Free = "Libre";
        public const string Busy = "Occupé";
        public const string Absent = "Absence";
        public const string Past = "Passé";

        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public string State { get; set; }
        public int? AppointmentId { get; set; }
        public string PatientName { get; set; }

        public bool IsFree
        {
            get { return State == Free; }
        }

        public string Label
        {
            get
            {
                string text = Start.ToString("HH:mm") + " – " + End.ToString("HH:mm") + "   " + State;
                if (!string.IsNullOrWhiteSpace(PatientName))
                    text += " : " + PatientName;
                return text;
            }
        }

        public override string ToString()
        {
            return Label;
        }
    }

    /// <summary>Ligne de rendez-vous enrichie (médecin, dossier, attente).</summary>
    public class ReceptionAppointmentRow
    {
        public int AppointmentId { get; set; }
        public int? PatientId { get; set; }
        public int DoctorId { get; set; }
        public string DoctorName { get; set; }
        public string PatientName { get; set; }
        public string PatientPhone { get; set; }
        public string MedicalRecordNumber { get; set; }
        public DateTime AppointmentDate { get; set; }
        public int DurationMinutes { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; }
        public string Notes { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public DateTime EndDate
        {
            get { return AppointmentDate.AddMinutes(DurationMinutes); }
        }

        public string TimeRange
        {
            get { return AppointmentDate.ToString("HH:mm") + " – " + EndDate.ToString("HH:mm"); }
        }

        public string StatusLabel
        {
            get { return AppointmentStatus.ToFrench(Status); }
        }

        /// <summary>Temps d'attente en salle (uniquement pour les patients arrivés).</summary>
        public string WaitingText
        {
            get
            {
                if (Status != AppointmentStatus.CheckedIn || !UpdatedAt.HasValue)
                    return "";

                int minutes = (int)Math.Max(0, (DateTime.Now - UpdatedAt.Value).TotalMinutes);
                return minutes < 60
                    ? minutes + " min"
                    : (minutes / 60) + " h " + (minutes % 60).ToString("00");
            }
        }
    }

    /// <summary>Indicateurs du tableau de bord de l'accueil.</summary>
    public class ReceptionDashboardData
    {
        public int TodayTotal { get; set; }
        public int TodayPending { get; set; }
        public int TodayCheckedIn { get; set; }
        public int TodayCompleted { get; set; }
        public int TodayCancelled { get; set; }
        public int TodayNoShow { get; set; }
        public int ActivePatients { get; set; }
        public int NewPatientsThisMonth { get; set; }
        public int AvailableDoctors { get; set; }
        public int WeekAppointments { get; set; }

        /// <summary>Taux d'occupation des créneaux du jour (0-100).</summary>
        public int OccupancyRate { get; set; }

        public List<ReceptionAppointmentRow> Upcoming { get; set; } = new List<ReceptionAppointmentRow>();
        public List<ReceptionAppointmentRow> WaitingRoom { get; set; } = new List<ReceptionAppointmentRow>();
    }

    /// <summary>Ligne de la liste des patients du secrétariat.</summary>
    public class PatientListRow
    {
        public int PatientId { get; set; }
        public string MedicalRecordNumber { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Gender { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? NextAppointment { get; set; }
        public DateTime? LastVisit { get; set; }

        public string FullName
        {
            get { return ((LastName ?? "") + " " + (FirstName ?? "")).Trim(); }
        }

        public string AgeText
        {
            get
            {
                if (!DateOfBirth.HasValue) return "";
                return PatientAge.Compute(DateOfBirth.Value) + " ans";
            }
        }

        public string StateText
        {
            get { return IsActive ? "Actif" : "Archivé"; }
        }
    }

    /// <summary>Résultat d'une vérification de disponibilité.</summary>
    public class AvailabilityResult
    {
        public bool IsAvailable { get; set; }
        public string Message { get; set; }

        public static AvailabilityResult Ok()
        {
            return new AvailabilityResult { IsAvailable = true, Message = "Créneau disponible." };
        }

        public static AvailabilityResult Refused(string message)
        {
            return new AvailabilityResult { IsAvailable = false, Message = message };
        }
    }

    /// <summary>Ligne de l'historique d'un rendez-vous.</summary>
    public class AppointmentHistoryRow
    {
        public DateTime ChangedAt { get; set; }
        public string Action { get; set; }
        public string Details { get; set; }
        public string ChangedBy { get; set; }
    }

    /// <summary>Statuts de rendez-vous partagés par toute l'application.</summary>
    public static class AppointmentStatus
    {
        public const string Scheduled = "Scheduled";
        public const string Confirmed = "Confirmed";
        public const string CheckedIn = "CheckedIn";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";
        public const string NoShow = "NoShow";

        public static string ToFrench(string status)
        {
            switch (status)
            {
                case Scheduled: return "Planifié";
                case Confirmed: return "Confirmé";
                case CheckedIn: return "En salle d'attente";
                case Completed: return "Terminé";
                case Cancelled: return "Annulé";
                case NoShow: return "Absent";
                default: return status ?? "";
            }
        }

        /// <summary>Statuts qui occupent réellement le créneau du médecin.</summary>
        public static bool BlocksSlot(string status)
        {
            return status == Scheduled || status == Confirmed || status == CheckedIn;
        }
    }

    public static class PatientAge
    {
        public static int Compute(DateTime birthDate)
        {
            DateTime today = DateTime.Today;
            int age = today.Year - birthDate.Year;
            if (birthDate.Date > today.AddYears(-age)) age--;
            return Math.Max(0, age);
        }
    }
}
