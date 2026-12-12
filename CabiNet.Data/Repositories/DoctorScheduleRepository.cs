using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using CabiNet.Data.Context;
using CabiNet.Models.Entities;

namespace CabiNet.Data.Repositories
{
    /// <summary>Horaires hebdomadaires et absences des médecins.</summary>
    public class DoctorScheduleRepository
    {
        public List<DoctorWorkingHours> GetWorkingHours(int doctorId)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.DoctorWorkingHours.AsNoTracking()
                    .Where(w => w.DoctorId == doctorId && w.IsActive)
                    .OrderBy(w => w.DayOfWeek).ThenBy(w => w.StartTime)
                    .ToList();
            }
        }

        /// <summary>Remplace en une transaction toutes les plages d'un médecin.</summary>
        public void ReplaceWorkingHours(int doctorId, List<DoctorWorkingHours> hours)
        {
            using (var db = new CabiNetDbContext())
            using (var tx = db.Database.BeginTransaction())
            {
                db.Database.ExecuteSqlCommand(
                    "DELETE FROM dbo.DoctorWorkingHours WHERE DoctorId = @p0", doctorId);

                foreach (var h in hours)
                {
                    h.DoctorId = doctorId;
                    h.IsActive = true;
                    db.DoctorWorkingHours.Add(h);
                }

                db.SaveChanges();
                tx.Commit();
            }
        }

        public List<DoctorAbsence> GetAbsences(int doctorId, DateTime rangeStart)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.DoctorAbsences.AsNoTracking()
                    .Where(a => a.DoctorId == doctorId && a.EndDate >= rangeStart)
                    .OrderBy(a => a.StartDate)
                    .ToList();
            }
        }

        public List<DoctorAbsence> GetAbsencesOverlapping(int doctorId, DateTime rangeStart, DateTime rangeEnd)
        {
            using (var db = new CabiNetDbContext())
            {
                return db.DoctorAbsences.AsNoTracking()
                    .Where(a => a.DoctorId == doctorId && a.StartDate < rangeEnd && a.EndDate > rangeStart)
                    .ToList();
            }
        }

        public int AddAbsence(DoctorAbsence absence)
        {
            using (var db = new CabiNetDbContext())
            {
                db.DoctorAbsences.Add(absence);
                db.SaveChanges();
                return absence.DoctorAbsenceId;
            }
        }

        public void DeleteAbsence(int absenceId)
        {
            using (var db = new CabiNetDbContext())
            {
                db.Database.ExecuteSqlCommand(
                    "DELETE FROM dbo.DoctorAbsences WHERE DoctorAbsenceId = @p0", absenceId);
            }
        }
    }
}
