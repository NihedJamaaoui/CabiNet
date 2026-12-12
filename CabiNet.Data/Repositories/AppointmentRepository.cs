using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    /// <summary>Accès aux rendez-vous via EF6. Le repository ne contient pas de règles métier.</summary>
    public class AppointmentRepository
    {
        public List<Appointment> GetForDoctor(
            int doctorId, DateTime day, string status, string keyword)
        {
            using (var db = new CabiNetDbContext())
            {
                var start = day.Date;
                var end = start.AddDays(1);
                var query = db.Appointments.AsNoTracking()
                    .Where(a => a.DoctorId == doctorId &&
                                a.AppointmentDate >= start &&
                                a.AppointmentDate < end);

                if (!string.IsNullOrWhiteSpace(status) && status != "Tous")
                    query = query.Where(a => a.Status == status);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    keyword = keyword.Trim();
                    query = query.Where(a =>
                        a.PatientNameSnapshot.Contains(keyword) ||
                        (a.PatientPhoneSnapshot != null &&
                         a.PatientPhoneSnapshot.Contains(keyword)) ||
                        (a.Reason != null && a.Reason.Contains(keyword)));
                }

                return query.OrderBy(a => a.AppointmentDate).ToList();
            }
        }

        public Appointment GetByIdForDoctor(int appointmentId, int doctorId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.AsNoTracking().FirstOrDefault(a =>
                    a.AppointmentId == appointmentId && a.DoctorId == doctorId);
            }
        }

        public bool PatientExistsAndIsActive(int patientId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.Patients.Any(p => p.PatientId == patientId && p.IsActive);
            }
        }

        public bool HasTimeConflict(
            int doctorId, DateTime start, int durationMinutes, int? excludedId)
        {
            var end = start.AddMinutes(durationMinutes);
            using (var db = new CabiNetDbContext())
            {
                return db.Appointments.Any(a =>
                    a.DoctorId == doctorId &&
                    (!excludedId.HasValue || a.AppointmentId != excludedId.Value) &&
                    (a.Status == "Scheduled" || a.Status == "Confirmed" ) &&
                    a.AppointmentDate < end &&
                    DbFunctions.AddMinutes(a.AppointmentDate, a.DurationMinutes) > start);
            }
        }

        public int Add(Appointment appointment)
        {
            using (var db = new CabiNetDbContext())
            {
                db.Appointments.Add(appointment);
                db.SaveChanges();
                return appointment.AppointmentId;
            }
        }

        public void Update(Appointment appointment)
        {
            using (var db = new CabiNetDbContext())
            {
                var current = db.Appointments.FirstOrDefault(a =>
                    a.AppointmentId == appointment.AppointmentId &&
                    a.DoctorId == appointment.DoctorId);

                if (current == null)
                    throw new InvalidOperationException("Rendez-vous introuvable.");

                current.PatientId = appointment.PatientId;
                current.PatientNameSnapshot = appointment.PatientNameSnapshot;
                current.PatientPhoneSnapshot = appointment.PatientPhoneSnapshot;
                current.AppointmentDate = appointment.AppointmentDate;
                current.DurationMinutes = appointment.DurationMinutes;
                current.Reason = appointment.Reason;
                current.Notes = appointment.Notes;
                current.UpdatedAt = DateTime.Now;
                db.SaveChanges();
            }
        }

        public void UpdateStatus(int appointmentId, int doctorId, string status)
        {
            using (var db = new CabiNetDbContext())
            {
                var appointment = db.Appointments.FirstOrDefault(a =>
                    a.AppointmentId == appointmentId && a.DoctorId == doctorId);

                if (appointment == null)
                    throw new InvalidOperationException("Rendez-vous introuvable.");

                appointment.Status = status;
                appointment.UpdatedAt = DateTime.Now;
                db.SaveChanges();
            }
        }
    }
}
