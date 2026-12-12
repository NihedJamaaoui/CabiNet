using System;
using System.Collections.Generic;
using System.Linq;
using CabiNet.Data.Repositories;
using CabiNet.Models.DTOs;
using CabiNet.Models.Entities;

namespace CabiNet.Business.Services
{
    /// <summary>
    /// Horaires hebdomadaires et absences des médecins.
    /// Si aucun horaire n'est configuré pour un médecin, un horaire par défaut
    /// est appliqué (lun-ven 08:00-12:00 / 14:00-18:00, sam 08:00-12:00) afin
    /// que la prise de rendez-vous fonctionne immédiatement.
    /// </summary>
    public class DoctorScheduleService
    {
        public const string PermissionView = "doctor_schedules.view";
        public const string PermissionManage = "doctor_schedules.manage";
        public const int DefaultSlotMinutes = 30;

        private readonly DoctorScheduleRepository _repository = new DoctorScheduleRepository();
        private readonly ReceptionAppointmentRepository _appointments = new ReceptionAppointmentRepository();
        private readonly PermissionAuthorizationService _authorization = new PermissionAuthorizationService();

        public static string DayName(int isoDay)
        {
            string[] names = { "", "Lundi", "Mardi", "Mercredi", "Jeudi", "Vendredi", "Samedi", "Dimanche" };
            return isoDay >= 1 && isoDay <= 7 ? names[isoDay] : "?";
        }

        public static int IsoDay(DateTime date)
        {
            return date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;
        }

        // ==========================================
        // HORAIRES
        // ==========================================

        public List<DoctorOption> GetDoctors(int userId)
        {
            Require(userId, PermissionView);
            return _appointments.GetDoctors();
        }

        /// <summary>Horaires configurés ou, à défaut, horaires par défaut (isDefault = true).</summary>
        public List<DoctorWorkingHours> GetWeeklyHours(int userId, int doctorId, out bool isDefault)
        {
            Require(userId, PermissionView);
            return GetEffectiveHours(doctorId, out isDefault);
        }

        /// <summary>Utilisé par le moteur de disponibilités (sans contrôle de permission UI).</summary>
        internal List<DoctorWorkingHours> GetEffectiveHours(int doctorId, out bool isDefault)
        {
            var hours = _repository.GetWorkingHours(doctorId);
            isDefault = hours.Count == 0;
            return isDefault ? BuildDefaultHours(doctorId) : hours;
        }

        public void SaveWeeklyHours(int userId, int doctorId, List<DoctorWorkingHours> hours)
        {
            Require(userId, PermissionManage);

            if (doctorId <= 0 || !_appointments.IsActiveDoctor(doctorId))
                throw new ArgumentException("Médecin invalide.");
            if (hours == null || hours.Count == 0)
                throw new ArgumentException("Définissez au moins une plage de travail.");

            foreach (var h in hours)
            {
                if (h.DayOfWeek < 1 || h.DayOfWeek > 7)
                    throw new ArgumentException("Jour de la semaine invalide.");
                if (h.EndTime <= h.StartTime)
                    throw new ArgumentException(DayName(h.DayOfWeek) +
                        " : l'heure de fin doit être après l'heure de début.");
                if ((h.EndTime - h.StartTime).TotalMinutes < h.SlotMinutes)
                    throw new ArgumentException(DayName(h.DayOfWeek) +
                        " : la plage est plus courte qu'un créneau.");
                if (h.SlotMinutes < 10 || h.SlotMinutes > 120)
                    throw new ArgumentException("La durée d'un créneau doit être comprise entre 10 et 120 minutes.");
            }

            // Les plages d'un même jour ne doivent pas se chevaucher.
            foreach (var day in hours.GroupBy(h => h.DayOfWeek))
            {
                var ordered = day.OrderBy(h => h.StartTime).ToList();
                for (int i = 1; i < ordered.Count; i++)
                    if (ordered[i].StartTime < ordered[i - 1].EndTime)
                        throw new ArgumentException(DayName(day.Key) + " : deux plages se chevauchent.");
            }

            _repository.ReplaceWorkingHours(doctorId, hours);
        }

        private static List<DoctorWorkingHours> BuildDefaultHours(int doctorId)
        {
            var list = new List<DoctorWorkingHours>();
            for (int d = 1; d <= 5; d++)
            {
                list.Add(Range(doctorId, d, 8, 12));
                list.Add(Range(doctorId, d, 14, 18));
            }
            list.Add(Range(doctorId, 6, 8, 12));
            return list;
        }

        private static DoctorWorkingHours Range(int doctorId, int day, int startHour, int endHour)
        {
            return new DoctorWorkingHours
            {
                DoctorId = doctorId,
                DayOfWeek = day,
                StartTime = TimeSpan.FromHours(startHour),
                EndTime = TimeSpan.FromHours(endHour),
                SlotMinutes = DefaultSlotMinutes,
                IsActive = true
            };
        }

        // ==========================================
        // ABSENCES
        // ==========================================

        public List<DoctorAbsence> GetUpcomingAbsences(int userId, int doctorId)
        {
            Require(userId, PermissionView);
            return _repository.GetAbsences(doctorId, DateTime.Today);
        }

        /// <summary>
        /// Enregistre une absence. Renvoie les rendez-vous déjà planifiés sur
        /// la période, que le secrétariat doit reporter (ils ne sont pas annulés
        /// automatiquement pour ne pas perdre l'information).
        /// </summary>
        public List<ReceptionAppointmentRow> AddAbsence(int userId, DoctorAbsence absence)
        {
            Require(userId, PermissionManage);

            if (absence == null) throw new ArgumentNullException("absence");
            if (!_appointments.IsActiveDoctor(absence.DoctorId))
                throw new ArgumentException("Médecin invalide.");
            if (absence.EndDate <= absence.StartDate)
                throw new ArgumentException("La fin de l'absence doit être après son début.");
            if (absence.EndDate < DateTime.Now)
                throw new ArgumentException("Impossible d'enregistrer une absence entièrement passée.");
            if ((absence.EndDate - absence.StartDate).TotalDays > 366)
                throw new ArgumentException("Une absence ne peut pas dépasser un an.");
            if (string.IsNullOrWhiteSpace(absence.Reason))
                throw new ArgumentException("Le motif de l'absence est obligatoire.");

            absence.Reason = absence.Reason.Trim();
            if (absence.Reason.Length > 300) absence.Reason = absence.Reason.Substring(0, 300);

            if (_repository.GetAbsencesOverlapping(absence.DoctorId, absence.StartDate, absence.EndDate).Any())
                throw new InvalidOperationException("Une absence existe déjà sur cette période.");

            absence.CreatedByUserId = userId;
            absence.CreatedAt = DateTime.Now;
            _repository.AddAbsence(absence);

            return _appointments
                .GetRange(absence.StartDate, absence.EndDate, absence.DoctorId, null, null)
                .Where(a => AppointmentStatus.BlocksSlot(a.Status))
                .ToList();
        }

        public void DeleteAbsence(int userId, int absenceId)
        {
            Require(userId, PermissionManage);
            _repository.DeleteAbsence(absenceId);
        }

        internal List<DoctorAbsence> GetAbsencesOverlapping(int doctorId, DateTime start, DateTime end)
        {
            return _repository.GetAbsencesOverlapping(doctorId, start, end);
        }

        private void Require(int userId, string permission)
        {
            if (userId <= 0) throw new ArgumentException("Session utilisateur invalide.");
            _authorization.EnsurePermission(userId, permission);
        }
    }
}
