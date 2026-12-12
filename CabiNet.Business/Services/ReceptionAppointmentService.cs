using System;
using System.Collections.Generic;
using System.Linq;
using CabiNet.Data.Repositories;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    /// <summary>
    /// Gestion des rendez-vous par le secrétariat médical, pour tous les médecins.
    ///
    /// MOTEUR DE DISPONIBILITÉ — un créneau est accepté seulement si :
    ///   1. il n'est pas dans le passé ;
    ///   2. le médecin est actif et marqué disponible ;
    ///   3. il est entièrement compris dans une plage de travail du médecin ;
    ///   4. il ne chevauche aucune absence du médecin ;
    ///   5. il ne chevauche aucun autre rendez-vous actif du médecin ;
    ///   6. le patient n'a pas déjà un rendez-vous au même moment (tous médecins).
    ///
    /// CYCLE DE VIE D'UN RENDEZ-VOUS :
    ///   Planifié → Confirmé → En salle d'attente → Terminé (par le médecin)
    ///   Planifié / Confirmé → Absent (une fois l'heure passée)
    ///   Planifié / Confirmé / En salle → Annulé (motif obligatoire)
    /// Chaque action est historisée dans AppointmentHistory.
    /// </summary>
    public class ReceptionAppointmentService
    {
        public const string PermissionView = "reception_appointments.view";
        public const string PermissionManage = "reception_appointments.manage";
        public const string PermissionCancel = "reception_appointments.cancel";
        public const string PermissionDashboard = "reception.dashboard.view";

        private readonly ReceptionAppointmentRepository _repository = new ReceptionAppointmentRepository();
        private readonly DoctorScheduleService _schedule = new DoctorScheduleService();
        private readonly PermissionAuthorizationService _authorization = new PermissionAuthorizationService();

        // ==========================================
        // LECTURE
        // ==========================================

        public List<DoctorOption> GetDoctors(int userId)
        {
            Require(userId, PermissionView);
            return _repository.GetDoctors();
        }

        public List<ReceptionAppointmentRow> GetAppointments(
            int userId, DateTime start, DateTime end, int? doctorId, string status, string keyword)
        {
            Require(userId, PermissionView);
            return _repository.GetRange(start, end, doctorId, status, keyword);
        }

        public Appointment GetById(int userId, int appointmentId)
        {
            Require(userId, PermissionView);
            return _repository.GetById(appointmentId);
        }

        public List<AppointmentHistoryRow> GetHistory(int userId, int appointmentId)
        {
            Require(userId, PermissionView);
            return _repository.GetHistory(appointmentId);
        }

        // ==========================================
        // DISPONIBILITÉS
        // ==========================================

        /// <summary>Découpe la journée d'un médecin en créneaux libres / occupés / absences.</summary>
        public List<TimeSlot> GetDaySlots(int userId, int doctorId, DateTime day)
        {
            Require(userId, PermissionView);

            var slots = new List<TimeSlot>();
            if (doctorId <= 0) return slots;

            bool isDefault;
            var ranges = _schedule.GetEffectiveHours(doctorId, out isDefault)
                .Where(h => h.DayOfWeek == DoctorScheduleService.IsoDay(day))
                .OrderBy(h => h.StartTime)
                .ToList();

            if (ranges.Count == 0) return slots;

            DateTime dayStart = day.Date;
            DateTime dayEnd = dayStart.AddDays(1);
            var appointments = _repository.GetBlockingForDoctor(doctorId, dayStart, dayEnd);
            var absences = _schedule.GetAbsencesOverlapping(doctorId, dayStart, dayEnd);
            DateTime now = DateTime.Now;

            foreach (var range in ranges)
            {
                int step = range.SlotMinutes > 0 ? range.SlotMinutes : DoctorScheduleService.DefaultSlotMinutes;
                DateTime cursor = dayStart + range.StartTime;
                DateTime rangeEnd = dayStart + range.EndTime;

                while (cursor.AddMinutes(step) <= rangeEnd)
                {
                    DateTime slotEnd = cursor.AddMinutes(step);
                    var slot = new TimeSlot { Start = cursor, End = slotEnd };

                    var busy = appointments.FirstOrDefault(a =>
                        a.AppointmentDate < slotEnd && a.AppointmentDate.AddMinutes(a.DurationMinutes) > cursor);

                    if (absences.Any(a => a.StartDate < slotEnd && a.EndDate > cursor))
                        slot.State = TimeSlot.Absent;
                    else if (busy != null)
                    {
                        slot.State = TimeSlot.Busy;
                        slot.AppointmentId = busy.AppointmentId;
                        slot.PatientName = busy.PatientNameSnapshot;
                    }
                    else if (slotEnd <= now)
                        slot.State = TimeSlot.Past;
                    else if (cursor < now)
                        slot.State = TimeSlot.Past;
                    else
                        slot.State = TimeSlot.Free;

                    slots.Add(slot);
                    cursor = slotEnd;
                }
            }

            return slots;
        }

        /// <summary>Vérifie les 6 règles du moteur de disponibilité.</summary>
        public AvailabilityResult CheckAvailability(
            int userId, int doctorId, DateTime start, int durationMinutes,
            int? patientId, int? excludedAppointmentId)
        {
            Require(userId, PermissionView);
            return Check(doctorId, start, durationMinutes, patientId, excludedAppointmentId);
        }

        private AvailabilityResult Check(
            int doctorId, DateTime start, int durationMinutes, int? patientId, int? excludedId)
        {
            DateTime end = start.AddMinutes(durationMinutes);

            // 1. Passé
            if (start < DateTime.Now.AddMinutes(-1))
                return AvailabilityResult.Refused("Impossible de planifier un rendez-vous dans le passé.");

            // 2. Médecin
            var doctor = _repository.GetDoctors().FirstOrDefault(d => d.DoctorId == doctorId);
            if (doctor == null)
                return AvailabilityResult.Refused("Médecin introuvable ou compte désactivé.");
            if (!doctor.IsAvailable)
                return AvailabilityResult.Refused("Dr " + doctor.FullName + " est marqué indisponible.");

            // 3. Horaires de travail
            bool isDefault;
            var ranges = _schedule.GetEffectiveHours(doctorId, out isDefault)
                .Where(h => h.DayOfWeek == DoctorScheduleService.IsoDay(start))
                .ToList();

            if (ranges.Count == 0)
                return AvailabilityResult.Refused("Dr " + doctor.FullName + " ne consulte pas le " +
                    DoctorScheduleService.DayName(DoctorScheduleService.IsoDay(start)).ToLowerInvariant() + ".");

            if (end.Date != start.Date ||
                !ranges.Any(r => start.TimeOfDay >= r.StartTime && end.TimeOfDay <= r.EndTime))
            {
                string plages = string.Join(", ", ranges.OrderBy(r => r.StartTime)
                    .Select(r => r.StartTime.ToString(@"hh\:mm") + "-" + r.EndTime.ToString(@"hh\:mm")));
                return AvailabilityResult.Refused("En dehors des horaires de consultation (" + plages + ").");
            }

            // 4. Absences
            var absence = _schedule.GetAbsencesOverlapping(doctorId, start, end).FirstOrDefault();
            if (absence != null)
                return AvailabilityResult.Refused("Médecin absent du " + absence.StartDate.ToString("dd/MM HH:mm") +
                    " au " + absence.EndDate.ToString("dd/MM HH:mm") + " (" + absence.Reason + ").");

            // 5. Conflit médecin
            var conflict = _repository.FindDoctorConflict(doctorId, start, durationMinutes, excludedId);
            if (conflict != null)
                return AvailabilityResult.Refused("Conflit : le médecin a déjà un rendez-vous de " +
                    conflict.AppointmentDate.ToString("HH:mm") + " à " +
                    conflict.AppointmentDate.AddMinutes(conflict.DurationMinutes).ToString("HH:mm") +
                    " (" + conflict.PatientNameSnapshot + ").");

            // 6. Conflit patient (tous médecins confondus)
            if (patientId.HasValue)
            {
                var patientConflict = _repository.FindPatientConflict(patientId.Value, start, durationMinutes, excludedId);
                if (patientConflict != null)
                    return AvailabilityResult.Refused("Conflit : le patient a déjà un rendez-vous à " +
                        patientConflict.AppointmentDate.ToString("dd/MM HH:mm") + ".");
            }

            return AvailabilityResult.Ok();
        }

        /// <summary>
        /// Propose les prochains créneaux libres d'un médecin (jusqu'à 60 jours),
        /// en tenant compte de la durée demandée.
        /// </summary>
        public List<DateTime> FindNextAvailableSlots(
            int userId, int doctorId, DateTime fromDate, int durationMinutes, int? patientId, int maxResults)
        {
            Require(userId, PermissionView);

            var result = new List<DateTime>();
            if (doctorId <= 0 || durationMinutes <= 0) return result;

            DateTime from = fromDate < DateTime.Now ? RoundUp(DateTime.Now, 5) : fromDate;
            DateTime horizon = from.Date.AddDays(60);

            bool isDefault;
            var hours = _schedule.GetEffectiveHours(doctorId, out isDefault);
            var busy = _repository.GetBlockingForDoctor(doctorId, from.Date, horizon);
            var absences = _schedule.GetAbsencesOverlapping(doctorId, from.Date, horizon);

            var doctor = _repository.GetDoctors().FirstOrDefault(d => d.DoctorId == doctorId);
            if (doctor == null || !doctor.IsAvailable) return result;

            for (DateTime day = from.Date; day < horizon && result.Count < maxResults; day = day.AddDays(1))
            {
                foreach (var range in hours.Where(h => h.DayOfWeek == DoctorScheduleService.IsoDay(day))
                                           .OrderBy(h => h.StartTime))
                {
                    int step = range.SlotMinutes > 0 ? range.SlotMinutes : DoctorScheduleService.DefaultSlotMinutes;
                    for (DateTime s = day + range.StartTime;
                         s.AddMinutes(durationMinutes) <= day + range.EndTime && result.Count < maxResults;
                         s = s.AddMinutes(step))
                    {
                        if (s < from) continue;
                        DateTime e = s.AddMinutes(durationMinutes);

                        if (busy.Any(a => a.AppointmentDate < e && a.AppointmentDate.AddMinutes(a.DurationMinutes) > s))
                            continue;
                        if (absences.Any(a => a.StartDate < e && a.EndDate > s))
                            continue;
                        if (patientId.HasValue &&
                            _repository.FindPatientConflict(patientId.Value, s, durationMinutes, null) != null)
                            continue;

                        result.Add(s);
                    }
                }
            }

            return result;
        }

        // ==========================================
        // CRÉATION / MODIFICATION
        // ==========================================

        public int Create(int userId, Appointment appointment, bool confirmed)
        {
            Require(userId, PermissionManage);
            PrepareAndValidate(appointment);

            var check = Check(appointment.DoctorId, appointment.AppointmentDate,
                appointment.DurationMinutes, appointment.PatientId, null);
            if (!check.IsAvailable)
                throw new InvalidOperationException(check.Message);

            appointment.AppointmentId = 0;
            appointment.CreatedByUserId = userId;
            appointment.CreatedAt = DateTime.Now;
            appointment.UpdatedAt = null;
            appointment.Status = AppointmentStatus.Scheduled;

            string details = "Rendez-vous du " + appointment.AppointmentDate.ToString("dd/MM/yyyy HH:mm") +
                             " (" + appointment.DurationMinutes + " min) avec " + DoctorName(appointment.DoctorId) +
                             (confirmed ? " — confirmé à la prise." : ".");

            return _repository.Add(appointment,
                confirmed ? AppointmentStatus.Confirmed : AppointmentStatus.Scheduled, userId, details);
        }

        /// <summary>Modification ou report : seuls les rendez-vous Planifiés / Confirmés sont modifiables.</summary>
        public void Update(int userId, Appointment appointment)
        {
            Require(userId, PermissionManage);
            PrepareAndValidate(appointment);

            var existing = _repository.GetById(appointment.AppointmentId);
            if (existing == null)
                throw new InvalidOperationException("Rendez-vous introuvable.");

            if (existing.Status != AppointmentStatus.Scheduled && existing.Status != AppointmentStatus.Confirmed)
                throw new InvalidOperationException("Seuls les rendez-vous planifiés ou confirmés peuvent être modifiés (statut actuel : " +
                    AppointmentStatus.ToFrench(existing.Status) + ").");

            bool moved = existing.AppointmentDate != appointment.AppointmentDate ||
                         existing.DoctorId != appointment.DoctorId ||
                         existing.DurationMinutes != appointment.DurationMinutes;

            if (moved || existing.PatientId != appointment.PatientId)
            {
                var check = Check(appointment.DoctorId, appointment.AppointmentDate,
                    appointment.DurationMinutes, appointment.PatientId, appointment.AppointmentId);
                if (!check.IsAvailable)
                    throw new InvalidOperationException(check.Message);
            }

            string action = moved ? "Report" : "Modification";
            string details = moved
                ? "Déplacé du " + existing.AppointmentDate.ToString("dd/MM/yyyy HH:mm") + " (" + DoctorName(existing.DoctorId) +
                  ") au " + appointment.AppointmentDate.ToString("dd/MM/yyyy HH:mm") + " (" + DoctorName(appointment.DoctorId) + ")."
                : "Informations du rendez-vous mises à jour.";

            _repository.Update(appointment, userId, action, details);

            // Un rendez-vous confirmé puis déplacé doit être reconfirmé auprès du patient.
            if (moved && existing.Status == AppointmentStatus.Confirmed)
                _repository.UpdateStatus(appointment.AppointmentId, AppointmentStatus.Scheduled, null, userId,
                    "Retour au statut Planifié : à reconfirmer auprès du patient après le report.");
        }

        // ==========================================
        // TRANSITIONS DE STATUT
        // ==========================================

        public void Confirm(int userId, int appointmentId)
        {
            Require(userId, PermissionManage);
            var a = Load(appointmentId);
            EnsureStatus(a, AppointmentStatus.Scheduled);
            _repository.UpdateStatus(appointmentId, AppointmentStatus.Confirmed, null, userId,
                "Confirmé auprès du patient.");
        }

        /// <summary>Accueil du patient : il passe en salle d'attente (uniquement le jour même).</summary>
        public void CheckIn(int userId, int appointmentId)
        {
            Require(userId, PermissionManage);
            var a = Load(appointmentId);
            EnsureStatus(a, AppointmentStatus.Scheduled, AppointmentStatus.Confirmed);

            if (a.AppointmentDate.Date != DateTime.Today)
                throw new InvalidOperationException("L'arrivée ne peut être enregistrée que le jour du rendez-vous.");

            if (a.PatientId.HasValue && !_repository.PatientIsActive(a.PatientId.Value))
                throw new InvalidOperationException("Le dossier du patient est archivé : réactivez-le d'abord.");

            int delay = (int)(DateTime.Now - a.AppointmentDate).TotalMinutes;
            string details = delay > 5 ? "Arrivée avec " + delay + " min de retard." : "Patient arrivé à l'heure.";
            _repository.UpdateStatus(appointmentId, AppointmentStatus.CheckedIn, null, userId, details);
        }

        /// <summary>Patient non venu : possible uniquement après l'heure prévue.</summary>
        public void MarkNoShow(int userId, int appointmentId)
        {
            Require(userId, PermissionManage);
            var a = Load(appointmentId);
            EnsureStatus(a, AppointmentStatus.Scheduled, AppointmentStatus.Confirmed);

            if (a.AppointmentDate > DateTime.Now)
                throw new InvalidOperationException("On ne peut déclarer un patient absent qu'après l'heure du rendez-vous.");

            _repository.UpdateStatus(appointmentId, AppointmentStatus.NoShow, null, userId, "Patient non présenté.");
        }

        public void Cancel(int userId, int appointmentId, string reason)
        {
            Require(userId, PermissionCancel);
            var a = Load(appointmentId);
            EnsureStatus(a, AppointmentStatus.Scheduled, AppointmentStatus.Confirmed, AppointmentStatus.CheckedIn);

            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 3)
                throw new ArgumentException("Le motif d'annulation est obligatoire.");

            reason = reason.Trim();
            if (reason.Length > 200) reason = reason.Substring(0, 200);

            _repository.UpdateStatus(appointmentId, AppointmentStatus.Cancelled, "Annulé : " + reason, userId,
                "Motif : " + reason);
        }

        // ==========================================
        // TABLEAU DE BORD
        // ==========================================

        public ReceptionDashboardData GetDashboard(int userId)
        {
            Require(userId, PermissionDashboard);

            DateTime today = DateTime.Today;
            var data = _repository.GetDashboardCounters(today);
            var todayRows = _repository.GetRange(today, today.AddDays(1), null, null, null);

            data.Upcoming = todayRows
                .Where(r => (r.Status == AppointmentStatus.Scheduled || r.Status == AppointmentStatus.Confirmed) &&
                            r.EndDate >= DateTime.Now)
                .OrderBy(r => r.AppointmentDate)
                .Take(12)
                .ToList();

            data.WaitingRoom = todayRows
                .Where(r => r.Status == AppointmentStatus.CheckedIn)
                .OrderBy(r => r.UpdatedAt ?? r.AppointmentDate)
                .ToList();

            // Médecins disponibles aujourd'hui + taux d'occupation des plages de travail.
            var doctors = _repository.GetDoctors().Where(d => d.IsAvailable).ToList();
            double openMinutes = 0;
            int available = 0;

            foreach (var d in doctors)
            {
                bool isDefault;
                var ranges = _schedule.GetEffectiveHours(d.DoctorId, out isDefault)
                    .Where(h => h.DayOfWeek == DoctorScheduleService.IsoDay(today)).ToList();

                if (ranges.Count == 0) continue;
                if (_schedule.GetAbsencesOverlapping(d.DoctorId, today.AddHours(12), today.AddHours(12).AddMinutes(1)).Any())
                    continue;

                available++;
                openMinutes += ranges.Sum(r => (r.EndTime - r.StartTime).TotalMinutes);
            }

            double bookedMinutes = todayRows
                .Where(r => r.Status != AppointmentStatus.Cancelled)
                .Sum(r => r.DurationMinutes);

            data.AvailableDoctors = available;
            data.OccupancyRate = openMinutes <= 0 ? 0 : (int)Math.Min(100, Math.Round(bookedMinutes * 100 / openMinutes));
            return data;
        }

        // ==========================================
        // OUTILS
        // ==========================================

        private void PrepareAndValidate(Appointment a)
        {
            if (a == null) throw new ArgumentNullException("appointment");

            if (a.DoctorId <= 0)
                throw new ArgumentException("Sélectionnez un médecin.");

            if (a.DurationMinutes < 10 || a.DurationMinutes > 240)
                throw new ArgumentException("La durée doit être comprise entre 10 et 240 minutes.");

            if (a.AppointmentDate.Second != 0 || a.AppointmentDate.Millisecond != 0)
                a.AppointmentDate = new DateTime(a.AppointmentDate.Year, a.AppointmentDate.Month,
                    a.AppointmentDate.Day, a.AppointmentDate.Hour, a.AppointmentDate.Minute, 0);

            // Patient connu : l'identité est reprise du dossier (source de vérité).
            if (a.PatientId.HasValue)
            {
                var patient = _repository.GetPatient(a.PatientId.Value);
                if (patient == null || !patient.IsActive)
                    throw new InvalidOperationException("Le patient sélectionné n'existe pas ou son dossier est archivé.");

                a.PatientNameSnapshot = (patient.LastName + " " + patient.FirstName).Trim();
                a.PatientPhoneSnapshot = patient.Phone;
            }
            else
            {
                // Nouveau patient non encore enregistré : nom + téléphone obligatoires
                // pour pouvoir le rappeler. Son dossier sera créé à son arrivée.
                if (string.IsNullOrWhiteSpace(a.PatientNameSnapshot))
                    throw new ArgumentException("Sélectionnez un patient ou saisissez au moins son nom.");
                if (string.IsNullOrWhiteSpace(a.PatientPhoneSnapshot))
                    throw new ArgumentException("Le téléphone est obligatoire pour un patient sans dossier.");
            }

            a.PatientNameSnapshot = a.PatientNameSnapshot.Trim();
            if (a.PatientNameSnapshot.Length > 201)
                throw new ArgumentException("Le nom du patient est trop long.");

            a.PatientPhoneSnapshot = string.IsNullOrWhiteSpace(a.PatientPhoneSnapshot) ? null : a.PatientPhoneSnapshot.Trim();
            if (a.PatientPhoneSnapshot != null && a.PatientPhoneSnapshot.Length > 30)
                throw new ArgumentException("Le téléphone ne doit pas dépasser 30 caractères.");

            a.Reason = string.IsNullOrWhiteSpace(a.Reason) ? null : a.Reason.Trim();
            if (a.Reason == null)
                throw new ArgumentException("Le motif du rendez-vous est obligatoire.");
            if (a.Reason.Length > 500)
                throw new ArgumentException("Le motif ne doit pas dépasser 500 caractères.");

            a.Notes = string.IsNullOrWhiteSpace(a.Notes) ? null : a.Notes.Trim();
            if (a.Notes != null && a.Notes.Length > 500)
                throw new ArgumentException("Les notes ne doivent pas dépasser 500 caractères.");
        }

        private Appointment Load(int appointmentId)
        {
            var a = _repository.GetById(appointmentId);
            if (a == null) throw new InvalidOperationException("Rendez-vous introuvable.");
            return a;
        }

        private static void EnsureStatus(Appointment a, params string[] allowed)
        {
            if (!allowed.Contains(a.Status))
                throw new InvalidOperationException(
                    "Action impossible : le rendez-vous est « " + AppointmentStatus.ToFrench(a.Status) + " ».");
        }

        private string DoctorName(int doctorId)
        {
            var d = _repository.GetDoctors().FirstOrDefault(x => x.DoctorId == doctorId);
            return d == null ? "médecin #" + doctorId : "Dr " + d.FullName;
        }

        private static DateTime RoundUp(DateTime value, int minutes)
        {
            var ticks = TimeSpan.FromMinutes(minutes).Ticks;
            return new DateTime((value.Ticks + ticks - 1) / ticks * ticks);
        }

        private void Require(int userId, string permission)
        {
            if (userId <= 0) throw new ArgumentException("Session utilisateur invalide.");
            _authorization.EnsurePermission(userId, permission);
        }
    }
}
