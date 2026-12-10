using ConnectionModule;
using emujv2Api.Constructor;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
using System.DirectoryServices.Protocols;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Reflection.Emit;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using static System.Collections.Specialized.BitVector32;

namespace emujv2Api.Model
{
    public class Lookup
    {
        public UserCons ValidateUser(string Userid, string Password)
        {
            // 1. Password must equal Userid (Emplid)
            if (string.IsNullOrEmpty(Userid) || string.IsNullOrEmpty(Password) || Password != Userid)
            {
                return null; // Return null immediately if password does not match Emplid
            }

            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            UserCons User = new UserCons();
            Dictionary<String, Object> TokenMain = new Dictionary<String, Object>();
            ConnectionModule.TokenFunc GenToken = new ConnectionModule.TokenFunc();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            User.Userid = Userid;

            // 2. INNER JOIN checks that user exists in staff_login AND is active in HR_MAIN
            SqlStr.Append(" SELECT a.status ");
            SqlStr.Append(" FROM HR_MAIN AS a ");
            SqlStr.Append(" INNER JOIN [mujDev].[dbo].[staff_login] AS b ");
            SqlStr.Append(" ON a.Emplid = b.staff_id ");
            SqlStr.Append(" WHERE b.staff_id = @Emplid ");
            SqlStr.Append(" AND a.status = @Status ");

            ParamTmp.Add("@Emplid", User.Userid);
            ParamTmp.Add("@Status", "A");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.HRCon, ref Salah);

            // 3. Check if user was found in staff_login and active in HR_MAIN
            if (Recc != null && Recc.Rows.Count > 0)
            {
                if (ValidateUser(ref User))
                {
                    CheckUserRoles(ref User);
                    Tempat(ref User);
                    TempatEng(ref User);

                    // Generate authentication token
                    TokenMain.Add("exp", DateTimeOffset.UtcNow.AddHours(5).ToUnixTimeSeconds());
                    TokenMain.Add("Userid", Userid);
                    TokenMain.Add("Nama", User.Nama);

                    User.TokenAdmin = GenToken.CreateToken(TokenMain);

                    return User; // Return populated user object
                }
            }

            // 4. Return null if user isn't in staff_login or is inactive
            return null;
        }

        private bool ValidateUser(ref UserCons User)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" SELECT Nama, DeptDesc, YOS, IC_New, Age, PhoneNumber, LocDesc, RegDesc, JobDesc, Deptid, Status ");
            SqlStr.Append(" FROM HR_Main ");
            SqlStr.Append(" WHERE Emplid = @Emplid ");
            SqlStr.Append(" AND Status = 'A' ");

            ParamTmp.Add("@Emplid", User.Userid);
            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.HRCon, ref Salah);

            // Added null check here to prevent crashes if DB connection fails
            if (Recc != null && Recc.Rows.Count > 0)
            {
                DataRow row = Recc.Rows[0]; // Access the first row directly instead of looping
                User.Nama = row["Nama"].ToString();
                User.Designation = row["JobDesc"].ToString();
                User.YrsService = row["YOS"].ToString();
                User.IC = row["IC_New"].ToString();
                User.Age = row["Age"].ToString();
                User.PhoneNumber = row["PhoneNumber"].ToString();
                User.Location = row["LocDesc"].ToString();
                User.Deptid = row["Deptid"].ToString();
                User.DeptName = row["DeptDesc"].ToString();
                User.Status = row["Status"].ToString();

                return true;
            }

            return false;
        }


        private void CheckUserRoles(ref UserCons User)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" Select a.usrlevel, b.ref_level_name From staff_login a inner join Ref_userlevel b on a.usrlevel = b.ref_level_no ");
            SqlStr.Append(" Where staff_id = @Emplid ");
            SqlStr.Append(" And staff_status = 'active' ");

            ParamTmp.Add("@Emplid", User.Userid);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            if (Recc.Rows.Count > 0)
            {
                foreach (DataRow row in Recc.Rows)
                {
                    User.Levelid = row["usrlevel"].ToString();
                    User.UserLevel = row["ref_level_name"].ToString();
                }
            }
            else
            {
                User.Levelid = "Unregistered";
                User.UserLevel = "Unregistered";
            }
        }

        private void Tempat(ref UserCons User)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            // Use LEFT JOINs so missing sections or KMUJs don't discard the entire row
            SqlStr.Append(" SELECT a.staff_id, a.kmuj, a.muj, ");
            SqlStr.Append("        c.section_id, c.section_name, ");
            SqlStr.Append("        b.kmuj_id, b.kmuj_name, ");
            SqlStr.Append("        d.region_id, d.region_name, d.region_nameE ");
            SqlStr.Append(" FROM staff_login AS a ");
            SqlStr.Append(" LEFT JOIN kmuj AS b ON a.muj = b.kmuj_value ");
            SqlStr.Append(" LEFT JOIN section AS c ON a.kmuj = c.section_val ");
            SqlStr.Append(" LEFT JOIN region AS d ON b.region_id = d.region_id ");
            SqlStr.Append(" WHERE a.staff_id = @Emplid ");

            ParamTmp.Add("@Emplid", User.Userid);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);

            if (Recc != null && Recc.Rows.Count > 0)
            {
                DataRow row = Recc.Rows[0];

                User.Region = row["region_name"] != DBNull.Value ? row["region_name"].ToString() : "";
                User.RegionEng = row["region_nameE"] != DBNull.Value ? row["region_nameE"].ToString() : "";
                User.Section = row["section_name"] != DBNull.Value ? row["section_name"].ToString() : "";
                User.KMUJ = row["kmuj_name"] != DBNull.Value ? row["kmuj_name"].ToString() : "";

                User.SectionVal = row["kmuj"] != DBNull.Value ? row["kmuj"].ToString() : "";
                User.KMUJVal = row["muj"] != DBNull.Value ? row["muj"].ToString() : "";
                User.RegionID = row["region_id"] != DBNull.Value ? row["region_id"].ToString() : "";
            }
        }

        private void TempatEng(ref UserCons User)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" select a.kmuj_name, b.region_nameE, b.region_name, b.region_id, c.staff_id ");
            SqlStr.Append(" from kmuj as a, region as b, staff_login as c ");
            SqlStr.Append(" where b.region_id = a.region_id ");
            SqlStr.Append(" and c.section = b.region_nameE  ");
            SqlStr.Append(" and staff_id = @Emplid");

            ParamTmp.Add("@Emplid", User.Userid);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            if (Recc.Rows.Count > 0)
            {
                foreach (DataRow row in Recc.Rows)
                {
                    User.RegionEng = row["region_nameE"].ToString();
                    User.Region = row["region_name"].ToString();
                    User.kmujEng = row["kmuj_name"].ToString();
                }
            }
            else
            {
                User.RegionEng = "null";
                User.kmujEng = "null";
            }

        }

        public string Reg(string Region)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" select a.kmuj_name, kmuj_value, b.region_nameE ");
            SqlStr.Append(" from kmuj as a, region as b ");
            SqlStr.Append(" where b.region_id = a.region_id ");
            SqlStr.Append(" and region_nameE = @Region ");

            ParamTmp.Add("@Region", Region);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);

        }

        public string RegMalay(string Region)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" select a.kmuj_name, kmuj_value, b.region_name ");
            SqlStr.Append(" from kmuj as a, region as b ");
            SqlStr.Append(" where b.region_id = a.region_id ");
            SqlStr.Append(" and region_name = @Region ");

            ParamTmp.Add("@Region", Region);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);

        }

        public string Kmuj(string Kmuj)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" select a.section_val, a.section_name, a.section_kmuj, b.kmuj_name ");
            SqlStr.Append(" from section as a, kmuj as b ");
            SqlStr.Append(" where section_kmuj = b.kmuj_value ");
            SqlStr.Append(" and kmuj_name = @Kmuj ");

            ParamTmp.Add("@Kmuj", Kmuj);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);

        }


        public string GetR1(string Kmuj, string Section, string Gang, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append("WITH ParsedAttendance AS ( ");
            SqlStr.Append("    SELECT ");
            SqlStr.Append("        LTRIM(RTRIM(m.n.value('.[1]', 'varchar(8000)'))) AS staff_id, ");
            SqlStr.Append("        rpt_code ");
            SqlStr.Append("    FROM ( ");
            SqlStr.Append("        SELECT ");
            SqlStr.Append("            staff_attd_no AS staff_id, ");
            SqlStr.Append("            rpt_code, ");
            SqlStr.Append("            CAST('<XMLRoot><RowData>' + REPLACE(staff_attd_no, ',', '</RowData><RowData>') + '</RowData></XMLRoot>' AS XML) AS x ");
            SqlStr.Append("        FROM [daily_form_attendancelist] ");
            SqlStr.Append("        WHERE staff_attd_no IS NOT NULL ");
            SqlStr.Append("    ) AS s ");
            SqlStr.Append("    CROSS APPLY s.x.nodes('/XMLRoot/RowData') AS m(n) ");
            SqlStr.Append(") ");
            SqlStr.Append("SELECT ");
            SqlStr.Append("    p.rpt_code, ");
            SqlStr.Append("    a.daily_date, ");
            SqlStr.Append("    a.daily_additional, ");
            SqlStr.Append("    ls.Nama, ");
            SqlStr.Append("    p.staff_id AS Emplid, ");
            SqlStr.Append("    ls.JobDesc, ");
            SqlStr.Append("    b.work_name, ");
            SqlStr.Append("    gd.staff_status, ");
            SqlStr.Append("    sl.leaveType_id, ");
            SqlStr.Append("    sl.remarks, ");
            SqlStr.Append("    wp.work_plan_type_code, ");
            SqlStr.Append("    h.staff_name, ");
            SqlStr.Append("    a.upd_user ");
            SqlStr.Append("FROM daily_form a ");
            SqlStr.Append("JOIN kerja b ON a.daily_worktype = b.id ");
            SqlStr.Append("JOIN kmuj c ON a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append("JOIN section d ON a.daily_sec = d.section_val ");
            SqlStr.Append("JOIN ParsedAttendance p ON a.rpt_code = p.rpt_code ");
            SqlStr.Append("LEFT JOIN [HR_MAIN].[dbo].[HR_MAIN] ls ON p.staff_id = LTRIM(RTRIM(ls.Emplid)) ");
            SqlStr.Append("LEFT JOIN gang_desc gd ON p.staff_id = LTRIM(RTRIM(gd.staff_no)) ");
            SqlStr.Append("LEFT JOIN staff_leave sl ON p.staff_id = LTRIM(RTRIM(sl.staff_no)) AND a.daily_date = sl.leave_date ");
            SqlStr.Append("LEFT JOIN staff_login h ON h.staff_id = LTRIM(RTRIM(a.upd_user)) ");
            SqlStr.Append("LEFT JOIN work_plan wp ON p.staff_id = wp.staff_no AND a.daily_date = wp.work_date AND p.rpt_code = wp.rpt_code ");
            SqlStr.Append("WHERE a.daily_date >= @MulaTarikh AND a.daily_date <= @AkhirTarikh ");
            SqlStr.Append("  AND c.kmuj_name = @Kmuj AND d.section_name = @Section ");
            SqlStr.Append("  AND ',' + CAST(a.daily_gang AS VARCHAR(50)) + ',' LIKE '%,' + LTRIM(RTRIM(CAST(REPLACE(@Gang, 'Gang', '') AS VARCHAR(50)))) + ',%' ");
            SqlStr.Append("  AND EXISTS ( ");
            SqlStr.Append("      SELECT 1 ");
            SqlStr.Append("      FROM staff_section ss ");
            SqlStr.Append("      WHERE ss.no_perkh = p.staff_id ");
            SqlStr.Append("        AND ss.gang_id = LTRIM(RTRIM(CAST(REPLACE(@Gang, 'Gang', '') AS VARCHAR(50)))) ");
            SqlStr.Append("  ) ");
            SqlStr.Append("ORDER BY p.staff_id, a.daily_date, b.work_name; ");

            ParamTmp.Add("@Kmuj", Kmuj);
            ParamTmp.Add("@Section", Section);
            ParamTmp.Add("@Gang", Gang);
            ParamTmp.Add("@MulaTarikh", SDate);
            ParamTmp.Add("@AkhirTarikh", EDate);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetR1Plan(string Kmuj, string Section, string Gang, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            // CTE: Parse comma-separated staff IDs directly from daily_form_attendancelist_plan
            SqlStr.Append("WITH ParsedAttendance AS ( ");
            SqlStr.Append("    SELECT LTRIM(RTRIM(m.n.value('.[1]', 'varchar(8000)'))) AS staff_id, rpt_code ");
            SqlStr.Append("    FROM ( ");
            SqlStr.Append("        SELECT staff_attd_no AS staff_id, rpt_code, ");
            SqlStr.Append("               CAST('<XMLRoot><RowData>' + REPLACE(staff_attd_no, ',', '</RowData><RowData>') + '</RowData></XMLRoot>' AS XML) AS x ");
            SqlStr.Append("        FROM [daily_form_attendancelist_plan] ");
            SqlStr.Append("        WHERE staff_attd_no IS NOT NULL ");
            SqlStr.Append("    ) AS s CROSS APPLY s.x.nodes('/XMLRoot/RowData') AS m(n) ");
            SqlStr.Append(") ");

            // Main Query
            SqlStr.Append("SELECT p.rpt_code, a.daily_date, a.daily_additional, ls.Nama, p.staff_id AS Emplid, ls.JobDesc, b.work_name, gd.staff_status, sl.leaveType_id, sl.remarks, wp.work_plan_type_code, h.staff_name, a.upd_user ");
            SqlStr.Append("FROM daily_form a ");
            SqlStr.Append("JOIN kerja b ON a.daily_worktype = b.id ");
            SqlStr.Append("JOIN kmuj c ON a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append("JOIN section d ON a.daily_sec = d.section_val ");
            SqlStr.Append("JOIN ParsedAttendance p ON a.rpt_code = p.rpt_code ");
            SqlStr.Append("LEFT JOIN [HR_MAIN].[dbo].[HR_MAIN] ls ON p.staff_id = LTRIM(RTRIM(ls.Emplid)) ");
            SqlStr.Append("LEFT JOIN gang_desc gd ON p.staff_id = LTRIM(RTRIM(gd.staff_no)) ");
            SqlStr.Append("LEFT JOIN staff_leave_plan sl ON p.staff_id = LTRIM(RTRIM(sl.staff_no)) AND a.daily_date = sl.leave_date ");
            SqlStr.Append("LEFT JOIN staff_login h ON h.staff_id = LTRIM(RTRIM(a.upd_user)) ");
            SqlStr.Append("LEFT JOIN work_plan_plan wp ON p.staff_id = wp.staff_no AND a.daily_date = wp.work_date AND p.rpt_code = wp.rpt_code ");

            SqlStr.Append("WHERE a.daily_date >= @MulaTarikh AND a.daily_date <= @AkhirTarikh ");
            SqlStr.Append("AND c.kmuj_name = @Kmuj AND d.section_name = @Section ");
            SqlStr.Append("AND ',' + CAST(a.daily_gang AS VARCHAR(50)) + ',' LIKE '%,' + LTRIM(RTRIM(CAST(REPLACE(@Gang, 'Gang', '') AS VARCHAR(50)))) + ',%' ");

            // Exclusion filter for Miscellaneous / work type ID = 60
            SqlStr.Append("AND b.id <> 60 AND UPPER(LTRIM(RTRIM(b.work_name))) NOT IN ('MISCELLANEOUS', 'MISCELLINIOUS') ");

            SqlStr.Append("AND EXISTS ( ");
            SqlStr.Append("    SELECT 1 ");
            SqlStr.Append("    FROM staff_section ss ");
            SqlStr.Append("    WHERE ss.no_perkh = p.staff_id ");
            SqlStr.Append("      AND ss.gang_id = LTRIM(RTRIM(CAST(REPLACE(@Gang, 'Gang', '') AS VARCHAR(50)))) ");
            SqlStr.Append(") ");
            SqlStr.Append("ORDER BY p.staff_id, a.daily_date, b.work_name; ");

            ParamTmp.Add("@Kmuj", Kmuj);
            ParamTmp.Add("@Section", Section);
            ParamTmp.Add("@Gang", Gang);
            ParamTmp.Add("@MulaTarikh", SDate);
            ParamTmp.Add("@AkhirTarikh", EDate);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetTotalKM(string Kmuj, string Section, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            string MulaTarikh = SDate;
            string AkhirTarikh = EDate;
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append(" SELECT * , ");
            SqlStr.Append(" (SELECT distinct(concat('KM ', effect_kmfrom, ' - ', effect_kmto))) as TotalKM ");
            SqlStr.Append(" FROM daily_form a ");
            SqlStr.Append(" JOIN ");
            SqlStr.Append(" kmuj c ON a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" JOIN ");
            SqlStr.Append(" section d ON a.daily_sec = d.section_val ");
            SqlStr.Append(" WHERE convert(datetime, a.daily_date, 103) >= @MulaTarikh AND convert(datetime, a.daily_date, 103) <= @AkhirTarikh ");
            SqlStr.Append(" AND c.kmuj_name = @Kmuj ");
            SqlStr.Append(" AND d.section_name = @Section ");

            ParamTmp.Add("@Kmuj", Kmuj);
            ParamTmp.Add("@Section", Section);
            ParamTmp.Add("@MulaTarikh", MulaTarikh);
            ParamTmp.Add("@AkhirTarikh", AkhirTarikh);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetFormList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append(" SELECT * , ");
            SqlStr.Append(" (SELECT distinct(concat('KM ', effect_kmfrom, ' - ', effect_kmto))) as TotalKM ");
            SqlStr.Append(" FROM daily_form a ");
            SqlStr.Append(" JOIN ");
            SqlStr.Append(" kmuj c ON a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" JOIN ");
            SqlStr.Append(" section d ON a.daily_sec = d.section_val ");
            SqlStr.Append(" WHERE daily_date >= @MulaTarikh AND daily_date <= @AkhirTarikh ");
            SqlStr.Append(" AND c.kmuj_name = @Kmuj ");
            SqlStr.Append(" AND d.section_name = @Section ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }



        public string GetTest()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            //string MulaTarikh = SDate;
            //string AkhirTarikh = EDate;
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            SqlStr.Append(" WITH DailyAttendances AS ( ");
            SqlStr.Append(" SELECT ");
            SqlStr.Append(" LTRIM(RTRIM(m.n.value('.[1]', 'varchar(8000)'))) AS staff_attdno_no, ");
            SqlStr.Append(" s.staff_attdno_updatedate, ");
            SqlStr.Append(" s.staff_attdno_rpt_id ");
            SqlStr.Append(" FROM ");
            SqlStr.Append(" ( ");
            SqlStr.Append(" SELECT  ");
            SqlStr.Append(" staff_attdno_no, ");
            SqlStr.Append(" staff_attdno_updatedate, ");
            SqlStr.Append(" staff_attdno_rpt_id, ");
            SqlStr.Append(" CAST('<XMLRoot><RowData>' + REPLACE(staff_attdno_no, ',', '</RowData><RowData>') + '</RowData></XMLRoot>' AS XML) AS x ");
            SqlStr.Append(" FROM   ");
            SqlStr.Append(" daily_form_attendancelistno ");
            SqlStr.Append(" ) AS s ");
            SqlStr.Append(" CROSS APPLY  ");
            SqlStr.Append(" s.x.nodes('/XMLRoot/RowData') AS m(n) ");
            SqlStr.Append(" ) ");
            SqlStr.Append(" SELECT * ");
            SqlStr.Append(" FROM  ");
            SqlStr.Append(" daily_form a ");
            SqlStr.Append(" JOIN  ");
            SqlStr.Append(" work_type b ON a.daily_worktype = b.id ");
            SqlStr.Append(" JOIN  ");
            SqlStr.Append(" kmuj c ON a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" JOIN  ");
            SqlStr.Append(" section d ON a.daily_sec = d.section_val ");
            SqlStr.Append(" JOIN ");
            SqlStr.Append(" DailyAttendances e ON a.daily_id = e.staff_attdno_rpt_id  ");
            SqlStr.Append(" WHERE convert(datetime, a.daily_date, 103) >= '04/04/2024' AND convert(datetime, a.daily_date, 103) <= '04/05/2024' ");
            SqlStr.Append(" AND c.kmuj_name = 'Gemas' ");
            SqlStr.Append(" AND d.section_name = 'Gemas' ");


            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }



        public string GetRegisteredUser()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append("SELECT Emplid, Nama, JobDesc, LocDesc, UnitDesc, RegDesc, Grade ");
            SqlStr.Append("FROM HR_MAIN ");
            SqlStr.Append("WHERE DeptDesc = 'Tracks Engineering' AND Status = 'A' ");
            SqlStr.Append("ORDER BY Emplid DESC");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.HRCon, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        public string GetUser()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append(" SELECT ");
            SqlStr.Append("     a.Emplid, ");
            SqlStr.Append("     a.Nama, ");
            SqlStr.Append("     CONCAT(a.JobDesc, ' | ', a.Grade) AS JobDesc, ");
            SqlStr.Append("     a.LocDesc, ");
            SqlStr.Append("     b.section, ");
            SqlStr.Append("     c.ref_level_name, ");
            SqlStr.Append("     b.staff_status ");
            SqlStr.Append(" FROM [HR_MAIN].[dbo].[HR_MAIN] AS a ");
            SqlStr.Append(" INNER JOIN staff_login AS b ");
            SqlStr.Append("     ON LTRIM(RTRIM(CAST(a.Emplid AS VARCHAR(50)))) = LTRIM(RTRIM(CAST(b.staff_id AS VARCHAR(50)))) ");
            SqlStr.Append(" INNER JOIN Ref_userlevel AS c ");
            SqlStr.Append("     ON LTRIM(RTRIM(CAST(b.usrlevel AS VARCHAR(50)))) = LTRIM(RTRIM(CAST(c.ref_level_no AS VARCHAR(50)))) ");
            SqlStr.Append(" WHERE LOWER(LTRIM(RTRIM(b.staff_status))) = 'active' ");
            SqlStr.Append(" ORDER BY a.Emplid ASC ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetLocation()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            OraDB DbCon = new OraDB();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append(" SELECT LCN_CODE,LCN_SHORT_NAME,LCN_ADDRESS,LCN_NAME, LCN_CITY, LCN_POST_CODE FROM T_LOCATION ");
            SqlStr.Append(" WHERE LCN_TYPE = 'S' order by LCN_NAME asc ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.spotConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        public string GetEngDetails(string StaffId)
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append(" SELECT Nama, Emplid, LocDesc, Grade, RegDesc, JobDesc FROM HR_MAIN ");
            SqlStr.Append(" WHERE DeptId = '300000' ");
            SqlStr.Append(" AND Status = 'A' ");
            SqlStr.Append(" AND Emplid LIKE '%' + @StaffId + '%' ");

            ParamTmp.Add("@StaffId", StaffId);
            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.HRCon, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        //guna
        public string GetUserDetails(string StaffId)
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append(" SELECT Nama, Emplid, LocDesc, Grade, RegDesc, DeptDesc, JobDesc FROM HR_MAIN ");
            SqlStr.Append(" WHERE DeptId = '300000' ");
            SqlStr.Append(" AND Status = 'A' ");
            SqlStr.Append(" AND Emplid = @StaffId ");

            ParamTmp.Add("@StaffId", StaffId);
            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.HRCon, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string Get(string StaffId)
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append(" SELECT a.*, b.*, c.kmuj_name, d.section_name, a.section  "); 
            SqlStr.Append(" FROM staff_login as a ");
            SqlStr.Append(" INNER JOIN Ref_userlevel as b ON a.usrlevel = b.ref_level_no ");
            SqlStr.Append(" LEFT JOIN [HR_MAIN].[dbo].[HR_MAIN] as hr ON a.staff_id = hr.emplid ");
            SqlStr.Append(" LEFT JOIN kmuj as c ON a.muj = c.kmuj_value ");
            SqlStr.Append(" LEFT JOIN section as d ON a.kmuj = d.section_val ");
            SqlStr.Append(" WHERE a.staff_id = @StaffId ");

            ParamTmp.Add("@StaffId", StaffId);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetGangDetails(string StaffId)
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();

            SqlStr.Append(" SELECT staff_no, staff_name, section_id, upd_by, upd_date, position, staff_status ");
            SqlStr.Append(" FROM gang_desc ");
            SqlStr.Append(" where staff_no = @StaffId ");

            ParamTmp.Add("@StaffId", StaffId);
            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        //view ganglist admin
        public string GetGListAdmin(string Kmuj, string Section, string Gang)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" SELECT ");
            SqlStr.Append("     b.Emplid, ");
            SqlStr.Append("     e.kmuj_name, ");
            SqlStr.Append("     d.section_name, ");
            SqlStr.Append("     b.Nama, ");
            SqlStr.Append("     c.gang_id, ");
            SqlStr.Append("     b.JobGrade, ");
            SqlStr.Append("     c.no_muj, ");
            SqlStr.Append("     c.no_section, ");
            SqlStr.Append("     UPPER(b.JobDesc) AS JobDesc ");
            SqlStr.Append(" FROM gang_desc AS a ");
            SqlStr.Append(" INNER JOIN [HR_MAIN].[dbo].[HR_MAIN] AS b ON a.staff_no = b.Emplid ");
            SqlStr.Append(" INNER JOIN staff_section AS c ON b.Emplid = c.no_perkh ");
            SqlStr.Append(" INNER JOIN kmuj AS e ON c.no_muj = e.kmuj_value ");
            SqlStr.Append(" INNER JOIN section AS d ON c.no_section = d.section_val AND d.section_kmuj = e.kmuj_value ");
            SqlStr.Append(" INNER JOIN Gang AS g ON c.gang_id = g.id ");
            SqlStr.Append(" WHERE b.Status = 'A' ");
            SqlStr.Append("   AND g.gang = @Gang ");
            SqlStr.Append("   AND (e.kmuj_name = @Kmuj OR d.section_name = @Section) ");
            SqlStr.Append(" ORDER BY b.Nama ASC; ");

            ParamTmp.Add("@Section", Section);
            ParamTmp.Add("@Kmuj", Kmuj);
            ParamTmp.Add("@Gang", Gang);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        //view ganglist normal
        public string GetGListNormal(string Kmuj, string Section, string Gang)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            if (Gang != null)
            {
                var gangArray = Gang.Split(',');

                SqlStr.Append(" SELECT ");
                SqlStr.Append("     b.Emplid, ");
                SqlStr.Append("     e.kmuj_name, ");
                SqlStr.Append("     d.section_name, ");
                SqlStr.Append("     c.no_muj, ");
                SqlStr.Append("     c.no_section, ");
                SqlStr.Append("     c.gang_id, ");
                SqlStr.Append("     b.Nama, ");
                SqlStr.Append("     b.JobGrade, ");
                SqlStr.Append("     UPPER(b.JobDesc) AS JobDesc, ");
                SqlStr.Append("     CONCAT('Gang ', c.gang_id) AS Gang ");

                SqlStr.Append(" FROM [HR_MAIN].[dbo].[HR_MAIN] AS b ");
                SqlStr.Append(" INNER JOIN staff_section AS c ON b.Emplid = c.no_perkh ");
                SqlStr.Append(" INNER JOIN section AS d ON c.no_section = d.section_val ");
                SqlStr.Append(" INNER JOIN kmuj AS e ON c.no_muj = e.kmuj_value AND d.section_kmuj = e.kmuj_value ");
                SqlStr.Append(" INNER JOIN gang_desc AS a ON a.staff_no = b.Emplid ");
                SqlStr.Append(" INNER JOIN Gang AS g ON c.gang_id = g.id ");

                SqlStr.Append(" WHERE d.section_name = @Section ");
                SqlStr.Append(" AND b.Status = 'A' ");

                SqlStr.Append(" AND g.gang IN (");
                for (int i = 0; i < gangArray.Length; i++)
                {
                    SqlStr.Append("@Gang" + i);
                    if (i < gangArray.Length - 1)
                    {
                        SqlStr.Append(",");
                    }
                }
                SqlStr.Append(") ");

                SqlStr.Append(" ORDER BY b.Nama ASC ");

                ParamTmp.Add("@Section", Section);
                for (int i = 0; i < gangArray.Length; i++)
                {
                    ParamTmp.Add("@Gang" + i, gangArray[i].Trim());
                }
            }

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        //view staff_attd_id
        public string GetAttdList(string RptCode)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" SELECT DISTINCT ");
            SqlStr.Append("     b.Emplid, ");
            SqlStr.Append("     b.Nama, ");
            SqlStr.Append("     b.JobGrade, ");
            SqlStr.Append("     UPPER(b.JobDesc) AS JobDesc, ");
            SqlStr.Append("     CONCAT('Gang ', c.gang_id) AS Gang ");
            SqlStr.Append(" FROM [HR_MAIN].[dbo].[HR_MAIN] AS b ");
            SqlStr.Append(" INNER JOIN staff_section AS c ");
            SqlStr.Append("     ON b.Emplid = c.no_perkh ");
            SqlStr.Append(" INNER JOIN section AS d ");
            SqlStr.Append("     ON c.no_section = d.section_val ");
            SqlStr.Append(" INNER JOIN kmuj AS e ");
            SqlStr.Append("     ON c.no_muj = e.kmuj_value AND d.section_kmuj = e.kmuj_value ");
            SqlStr.Append(" INNER JOIN gang_desc AS a ");
            SqlStr.Append("     ON a.staff_no = b.Emplid ");
            SqlStr.Append(" INNER JOIN Gang AS g ");
            SqlStr.Append("     ON c.gang_id = g.id ");
            SqlStr.Append(" INNER JOIN [mujDev].[dbo].[daily_form_attendancelist] AS att ");
            SqlStr.Append("     ON CONCAT(',', att.staff_attd_no, ',') LIKE CONCAT('%,', b.Emplid, ',%') ");
            SqlStr.Append(" WHERE b.Status = 'A' ");
            SqlStr.Append(" AND att.rpt_code = @RptCode ");

            ParamTmp.Add("@RptCode", RptCode);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }




        public string GetCheckList(string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            string MulaTarikh = SDate;
            string AkhirTarikh = EDate;

            SqlStr.Append(" SELECT ");
            SqlStr.Append("      r.region_name AS Wilayah, ");
            SqlStr.Append("      c.kmuj_name AS KMUJ, ");
            SqlStr.Append("      d.section_name AS MUJ, ");
            SqlStr.Append("      a.daily_date, ");
            SqlStr.Append("      w.work_name, ");
            SqlStr.Append("      a.rpt_code, ");
            SqlStr.Append("      a.daily_gang, ");
            SqlStr.Append("      ISNULL(p.work_dp, 0) AS Work_DP, ");
            SqlStr.Append("      ISNULL(p.work_up, 0) AS Work_UP, ");
            SqlStr.Append("      ISNULL(p.work_pl, 0) AS Work_PL, ");
            SqlStr.Append("      COALESCE(NULLIF(LTRIM(RTRIM(validator.staff_name)), ''), CAST(a.validated_by AS VARCHAR(50))) AS validated_name, a.validated_at, ");
            SqlStr.Append("      COALESCE(NULLIF(LTRIM(RTRIM(verifier.staff_name)), ''), CAST(a.verified_by AS VARCHAR(50))) AS verifier_name, a.verified_at ");
            SqlStr.Append(" FROM section d ");
            SqlStr.Append(" INNER JOIN kmuj c ON d.section_kmuj = c.kmuj_value ");
            SqlStr.Append(" INNER JOIN region r ON c.region_id = r.region_id ");
            SqlStr.Append(" LEFT JOIN daily_form a ON a.daily_sec = d.section_val ");
            SqlStr.Append("      AND a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append("      AND a.daily_date >= @MulaTarikh ");
            SqlStr.Append("      AND a.daily_date <= @AkhirTarikh ");
            SqlStr.Append(" LEFT JOIN kerja w ON a.daily_worktype = w.id ");
            SqlStr.Append(" LEFT JOIN work_plan_total_pax p ON a.rpt_code = p.rpt_code AND a.daily_date = p.work_date ");
            SqlStr.Append(" LEFT JOIN staff_login validator ON LTRIM(RTRIM(CAST(a.validated_by AS VARCHAR(50)))) = LTRIM(RTRIM(CAST(validator.staff_id AS VARCHAR(50)))) ");
            SqlStr.Append(" LEFT JOIN staff_login verifier ON LTRIM(RTRIM(CAST(a.verified_by AS VARCHAR(50)))) = LTRIM(RTRIM(CAST(verifier.staff_id AS VARCHAR(50)))) ");
            SqlStr.Append(" ORDER BY r.region_name DESC, c.kmuj_name ASC, d.section_name ASC, a.daily_date ASC ");

            ParamTmp.Add("@MulaTarikh", MulaTarikh);
            ParamTmp.Add("@AkhirTarikh", AkhirTarikh);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetGangPax(string Kmuj, string Section, string Gang)
        {
            // 1. Guard clause: If Gang is missing, return 0 pax immediately
            if (string.IsNullOrWhiteSpace(Gang))
            {
                var emptyResult = new[] { new { count = "0 pax" } };
                return JsonConvert.SerializeObject(emptyResult, Formatting.Indented);
            }

            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            var gangArray = Gang.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            SqlStr.Append(" SELECT CONCAT(COUNT(*), ' pax') AS [count] ");
            SqlStr.Append(" FROM ( ");
            SqlStr.Append("     SELECT DISTINCT b.Emplid, e.kmuj_name, d.section_name, b.Nama, b.JobGrade, UPPER(b.JobDesc) AS JobDesc ");
            SqlStr.Append("     FROM gang_desc AS a ");
            SqlStr.Append("     INNER JOIN [HR_MAIN].[dbo].[HR_MAIN] AS b ON a.staff_no = b.Emplid ");
            SqlStr.Append("     INNER JOIN staff_section AS c ON b.Emplid = c.no_perkh ");
            SqlStr.Append("     INNER JOIN Gang AS g ON c.gang_id = g.id ");
            SqlStr.Append("     INNER JOIN section AS d ON c.no_section = d.section_val ");
            SqlStr.Append("     INNER JOIN kmuj AS e ON c.no_muj = e.kmuj_value AND d.section_kmuj = e.kmuj_value ");
            SqlStr.Append("     WHERE d.section_name = @Section ");
            SqlStr.Append("     AND b.Status = 'A' ");

            // 2. Safely add the IN clause
            SqlStr.Append("     AND g.gang IN (");
            for (int i = 0; i < gangArray.Length; i++)
            {
                SqlStr.Append("@Gang" + i);
                if (i < gangArray.Length - 1)
                {
                    SqlStr.Append(", ");
                }
                ParamTmp.Add("@Gang" + i, gangArray[i].Trim());
            }
            SqlStr.Append(") ");

            SqlStr.Append(" ) AS tbl ");

            ParamTmp.Add("@Section", Section);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        public string GetCutiList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select cuti_id, cuti_code, UPPER(LEFT(cuti_name,1))+LOWER(SUBSTRING(cuti_name,2,LEN(cuti_name))) as cuti_name ");
            SqlStr.Append(" from Ref_Cuti ");
            SqlStr.Append(" order by cuti_name asc ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetRegionList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select region_id, region_name, region_nameE from region order by region_name asc");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetSectionList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select section_id, section_name, section_val from section order by section_name asc ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string KMUJList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select kmuj_id, kmuj_name, kmuj_value from kmuj order by kmuj_name");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GangList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select id, gang from gang ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetUserLevelList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select ref_level_id, ref_level_no, ref_level_name from Ref_userlevel");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetKerja(string Kmuj, string Section, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            Dictionary<string, object> ParamTmp = new Dictionary<string, object>();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            string[] formats = { "yyyy-MM-dd", "yyyy/MM/dd", "dd/MM/yyyy" };

            if (!DateTime.TryParseExact(SDate, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime MulaTarikh) ||
                !DateTime.TryParseExact(EDate, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime AKhirTarikh))
            {
                return JsonConvert.SerializeObject(new { message = "Invalid date format" });
            }

            SqlStr.Append(";WITH CurrentAttendance AS ( ");
            SqlStr.Append("    SELECT DISTINCT s.rpt_code, LTRIM(RTRIM(m.n.value('.[1]', 'varchar(8000)'))) AS staff_no ");
            SqlStr.Append("    FROM daily_form_attendancelist AS s ");
            SqlStr.Append("    CROSS APPLY (SELECT CAST('<XMLRoot><RowData>' + REPLACE(s.staff_attd_no, ',', '</RowData><RowData>') + '</RowData></XMLRoot>' AS XML) AS x) AS parsed ");
            SqlStr.Append("    CROSS APPLY parsed.x.nodes('/XMLRoot/RowData') AS m(n) ");
            SqlStr.Append("    WHERE s.staff_attd_no IS NOT NULL AND LTRIM(RTRIM(s.staff_attd_no)) <> '' ");
            SqlStr.Append("), AttendanceTotals AS ( ");
            SqlStr.Append("    SELECT wp.work_date, wp.rpt_code, df.daily_worktype, ");
            SqlStr.Append("           COUNT(DISTINCT CASE WHEN LOWER(LTRIM(RTRIM(wp.work_plan_type_code))) IN ('dp', 'up') THEN LTRIM(RTRIM(wp.staff_no)) END) AS attendance_count ");
            SqlStr.Append("    FROM work_plan AS wp ");
            SqlStr.Append("    INNER JOIN daily_form AS df ON df.rpt_code = wp.rpt_code AND df.daily_date = wp.work_date ");
            SqlStr.Append("    INNER JOIN CurrentAttendance AS ca ON ca.rpt_code = wp.rpt_code AND ca.staff_no = LTRIM(RTRIM(wp.staff_no)) ");
            SqlStr.Append("    WHERE wp.work_date BETWEEN @MulaTarikh AND @AkhirTarikh ");
            SqlStr.Append("    GROUP BY wp.work_date, wp.rpt_code, df.daily_worktype ");
            SqlStr.Append(") ");

            List<string> caseStatements = new List<string>();
            int dayCount = 0;
            for (DateTime date = MulaTarikh; date <= AKhirTarikh; date = date.AddDays(1))
            {
                string dateParam = "@loopDate" + dayCount;
                // Count live DP/UP staff for this exact date and report/work type.
                caseStatements.Add($@"
                    SUM(CASE 
                        WHEN (e.kmuj_name = @Kmuj AND d.section_name = @Section) AND 
                             c.daily_date = {dateParam} THEN 
                             ISNULL(att.attendance_count, 0)
                        ELSE 0 
                    END) AS [{date.ToString("dd/MM/yyyy")}] ");

                        ParamTmp.Add(dateParam, date.ToString("yyyy-MM-dd"));
                        dayCount++;
                    }

                    string sumColumn = @"
                        SUM(CASE 
                            WHEN (e.kmuj_name = @Kmuj AND d.section_name = @Section) AND 
                                 c.daily_date BETWEEN @MulaTarikh AND @AkhirTarikh THEN
                                 ISNULL(att.attendance_count, 0)
                            ELSE 0 
                        END) AS TotalTime";


            SqlStr.Append("SELECT ");
            SqlStr.Append("    a.work_cat_id, a.work_cat_name, b.work_name, c.daily_additional, c.daily_timetaken, f.staff_name, c.rpt_code, m.staff_name AS validated_name, c.validated_at, v.staff_name AS verifier_name, c.verified_at, ");
            SqlStr.Append(string.Join(", ", caseStatements));
            SqlStr.Append(", ");
            SqlStr.Append(sumColumn);
            SqlStr.Append(" FROM Ref_kerja AS a ");
            SqlStr.Append("LEFT JOIN kerja AS b ON a.work_cat_id = b.work_cat_id ");
            SqlStr.Append("LEFT JOIN daily_form AS c ON b.id = c.daily_worktype ");
            SqlStr.Append("    AND c.daily_date BETWEEN @MulaTarikh AND @AkhirTarikh ");
            SqlStr.Append("    AND EXISTS (SELECT 1 FROM section AS sectionFilter WHERE sectionFilter.section_val = c.daily_sec AND sectionFilter.section_name = @Section) ");
            SqlStr.Append("    AND EXISTS (SELECT 1 FROM kmuj AS kmujFilter WHERE kmujFilter.kmuj_value = c.daily_kmuj AND kmujFilter.kmuj_name = @Kmuj) ");
            SqlStr.Append("LEFT JOIN AttendanceTotals AS att ON c.rpt_code = att.rpt_code AND c.daily_date = att.work_date AND c.daily_worktype = att.daily_worktype ");
            SqlStr.Append("LEFT JOIN section AS d ON d.section_val = c.daily_sec ");
            SqlStr.Append("LEFT JOIN kmuj AS e ON e.kmuj_value = c.daily_kmuj ");
            SqlStr.Append("LEFT JOIN staff_login AS f ON f.staff_id = c.upd_user ");
            SqlStr.Append("LEFT JOIN staff_login AS v ON v.staff_id = c.verified_by ");
            SqlStr.Append("LEFT JOIN staff_login AS m ON m.staff_id = c.validated_by ");

            SqlStr.Append("GROUP BY a.work_cat_id, a.work_cat_name, b.work_name, f.staff_name, c.daily_additional, c.daily_timetaken, c.rpt_code, m.staff_name, v.staff_name, c.validated_at, c.verified_at ");
            SqlStr.Append("ORDER BY CAST(a.work_cat_id AS INT) ASC;");

            ParamTmp.Add("@Kmuj", Kmuj);
            ParamTmp.Add("@Section", Section);
            ParamTmp.Add("@MulaTarikh", MulaTarikh.ToString("yyyy-MM-dd"));
            ParamTmp.Add("@AkhirTarikh", AKhirTarikh.ToString("yyyy-MM-dd"));

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);

            if (Recc.Rows.Count == 0)
            {
                return JsonConvert.SerializeObject(new { message = "No data found" });
            }

            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        public string GetLineConditionList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select cond_id, cond_name from condition");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetBranchList()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select branch_id, branch_name from branch_line");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetCategory()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select category_id, category_name from category");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetCategoryDetails()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select id, details, details_code from category_details order by details asc");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetWorkType()
        {
            StringBuilder SqlStr = new StringBuilder();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append("select id, unit, work_cat_id, work_name from kerja");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetWorkUnit(string WorkUnit)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" select unit from kerja ");
            SqlStr.Append(" where work_name = @WorkUnit ");

            ParamTmp.Add("@WorkUnit", WorkUnit);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetReportDetails(string RptCode)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" select rpt_code from daily_form ");
            SqlStr.Append(" where rpt_code = @RptCode ");

            ParamTmp.Add("@RptCode", RptCode);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetDailyReport(string Region, string Kmuj, string Section, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            string MulaTarikh = SDate;
            string AkhirTarikh = EDate;

            SqlStr.Append(" select b.region_name, c.kmuj_name, d.section_name, (select concat('Gang ', a.daily_gang)) as Gang, ");
            SqlStr.Append(" a.daily_date, f.work_name, a.upd_user, a.upd_date, a.validated_at, a.validated_by, a.verified_at, a.verified_by, ");
            SqlStr.Append(" (select concat(a.daily_total, ' ', a.daily_unit)) as output, ");
            SqlStr.Append(" a.effect_kmfrom, a.effect_kmto, a.daily_condition, a.daily_workers, ");
            SqlStr.Append(" (select concat(e.category_name, ' ( ', a.category_details, ' )')) as daily_category, ");
            SqlStr.Append(" (select concat(a.daily_timestart, ' - ', a.daily_timelast, ' ', '(', a.daily_timetaken, ')')) as Time, ");
            SqlStr.Append(" a.daily_additional, a.rpt_code, a.upd_user ");
            SqlStr.Append(" from daily_form as a ");
            SqlStr.Append(" left join region as b on a.daily_section = b.region_id ");
            SqlStr.Append(" left join kmuj as c on a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" left join section as d on a.daily_sec = d.section_val ");
            SqlStr.Append(" left join category as e on a.daily_category = e.category_id ");
            SqlStr.Append(" left join work_type as f on a.daily_worktype = f.id ");
            SqlStr.Append(" where daily_date >= @MulaTarikh ");
            SqlStr.Append(" and daily_date <= @AkhirTarikh ");

            ParamTmp.Add("@MulaTarikh", MulaTarikh);
            ParamTmp.Add("@AkhirTarikh", AkhirTarikh);

            if (!string.IsNullOrEmpty(Region) && Region != "Select Region")
            {
                SqlStr.Append(" and b.region_name = @Region ");
                ParamTmp.Add("@Region", Region);
            }

            if (!string.IsNullOrEmpty(Kmuj) && Kmuj != "Select KMUJ")
            {
                SqlStr.Append(" and c.kmuj_name = @Kmuj ");
                ParamTmp.Add("@Kmuj", Kmuj);
            }

            if (!string.IsNullOrEmpty(Section) && Section != "Select Section")
            {
                SqlStr.Append(" and d.section_name = @Section ");
                ParamTmp.Add("@Section", Section);
            }

            SqlStr.Append(" order by a.daily_date asc ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        public string GetDailyReportEngineer(string Region, string Kmuj, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" select b.region_name, c.kmuj_name, d.section_name, (select concat('Gang ', a.daily_gang)) as Gang, ");
            SqlStr.Append(" a.daily_date, f.work_name, a.upd_user, a.upd_date, ");
            SqlStr.Append(" (select concat(a.daily_total, ' ', a.daily_unit)) as output, ");
            SqlStr.Append(" a.effect_kmfrom, a.effect_kmto, a.daily_condition, a.daily_workers, ");
            SqlStr.Append(" (select concat(e.category_name, ' ( ', a.category_details, ' )')) as daily_category, ");
            SqlStr.Append(" (select concat(a.daily_timestart, ' - ', a.daily_timelast, ' ', '(', a.daily_timetaken, ')')) as Time, ");
            SqlStr.Append(" a.daily_additional, a.rpt_code, a.upd_user ");
            SqlStr.Append(" from daily_form as a ");
            SqlStr.Append(" left join region as b on a.daily_section = b.region_id ");
            SqlStr.Append(" left join kmuj as c on a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" left join category as e on a.daily_category = e.category_id ");
            SqlStr.Append(" left join work_type as f on a.daily_worktype = f.id ");
            SqlStr.Append(" left join section as d on a.daily_sec = d.section_val "); 
            SqlStr.Append(" where daily_date >= @MulaTarikh ");
            SqlStr.Append(" and daily_date <= @AkhirTarikh ");

            ParamTmp.Add("@MulaTarikh", SDate);
            ParamTmp.Add("@AkhirTarikh", EDate);

            if (!string.IsNullOrEmpty(Region) && Region != "Select Region")
            {
                SqlStr.Append(" and b.region_name = @Region ");
                ParamTmp.Add("@Region", Region);
            }

            if (!string.IsNullOrEmpty(Kmuj) && Kmuj != "Select KMUJ")
            {
                SqlStr.Append(" and c.kmuj_name = @Kmuj ");
                ParamTmp.Add("@Kmuj", Kmuj);
            }

            SqlStr.Append(" order by a.daily_date asc ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        public string GetDailyReportCI(string Gang, string Category, string Section, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            string MulaTarikh = SDate;
            string AkhirTarikh = EDate;

            SqlStr.Append(" select b.region_name, c.kmuj_name, d.section_name, (select concat('Gang ', a.daily_gang)) as Gang, ");
            SqlStr.Append(" a.daily_date, f.work_name, a.upd_user, a.upd_date, ");
            SqlStr.Append(" (select concat(a.daily_total, ' ', a.daily_unit)) as output,  ");
            SqlStr.Append(" a.effect_kmfrom, a.effect_kmto, a.daily_condition, a.daily_workers,  ");
            SqlStr.Append(" (select concat(e.category_name, ' ( ', a.category_details, ' )')) as daily_category, ");
            SqlStr.Append(" (select concat(a.daily_timestart, ' - ', a.daily_timelast, ' ', '(', a.daily_timetaken, ')')) as Time, ");
            SqlStr.Append(" a.daily_additional, a.rpt_code ");
            SqlStr.Append(" from daily_form as a, region as b, kmuj as c, section as d, category as e, work_type as f ");
            SqlStr.Append(" where daily_date >= @MulaTarikh ");
            SqlStr.Append(" and daily_date <= @AkhirTarikh ");
            SqlStr.Append(" and a.daily_section = b.region_id ");
            SqlStr.Append(" and a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" and a.daily_sec = d.section_val ");
            SqlStr.Append(" and a.daily_category = e.category_id ");
            SqlStr.Append(" and a.daily_worktype = f.id ");

            if (Category == "Normal" || Category == "Line Block" || Category == "Emergency" || Category == "Off Track")
            {
                SqlStr.Append(" and d.section_name = @Section ");
                SqlStr.Append(" and e.category_name = @Category ");
            }

            else
            {
                SqlStr.Append(" and d.section_name = @Section ");
            }

            SqlStr.Append(" order by convert(datetime, daily_date, 103) asc ");


            ParamTmp.Add("@Section", Section);
            ParamTmp.Add("@Category", Category);
            ParamTmp.Add("@MulaTarikh", MulaTarikh);
            ParamTmp.Add("@AkhirTarikh", AkhirTarikh);


            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }



        public string GetDailyReportNormal(string Section, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            string MulaTarikh = SDate;
            string AkhirTarikh = EDate;

            SqlStr.Append(" select b.region_name, c.kmuj_name, d.section_name, (select concat('Gang ', a.daily_gang)) as Gang, ");
            SqlStr.Append(" a.daily_date, f.work_name, a.upd_user, a.upd_date, ");
            SqlStr.Append(" (select concat(a.daily_total, ' ', a.daily_unit)) as output, ");
            SqlStr.Append(" a.effect_kmfrom, a.effect_kmto, a.daily_condition, a.daily_workers, ");
            SqlStr.Append(" (select concat(e.category_name, ' ( ', a.category_details, ' )')) as daily_category, ");
            SqlStr.Append(" (select concat(a.daily_timestart, ' - ', a.daily_timelast, ' ', '(', a.daily_timetaken, ')')) as Time, ");
            SqlStr.Append(" a.daily_additional, a.rpt_code ");
            SqlStr.Append(" from daily_form as a, region as b, kmuj as c, section as d, category as e, work_type as f ");
            SqlStr.Append(" where daily_date >= @MulaTarikh ");
            SqlStr.Append(" and daily_date <= @AkhirTarikh ");
            SqlStr.Append(" and a.daily_section = b.region_id ");
            SqlStr.Append(" and a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" and a.daily_sec = d.section_val ");
            SqlStr.Append(" and a.daily_category = e.category_id ");
            SqlStr.Append(" and a.daily_worktype = f.id ");
            SqlStr.Append(" and d.section_name = @Section ");
            SqlStr.Append(" order by convert(datetime, daily_date, 103) asc ");


            ParamTmp.Add("@Section", Section);
            ParamTmp.Add("@MulaTarikh", MulaTarikh);
            ParamTmp.Add("@AkhirTarikh", AkhirTarikh);


            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        //FormList -------------------------------------------
        public string GetFormListAdmin(string Region, string Kmuj, string Section, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            string MulaTarikh = SDate;
            string AkhirTarikh = EDate;

            SqlStr.Append(" select b.region_name, c.kmuj_name, d.section_name, (select concat('Gang ', a.daily_gang)) as Gang, ");
            SqlStr.Append(" a.daily_date,  f.work_name, a.upd_user, a.upd_date, ");
            SqlStr.Append(" (select concat(a.daily_total, ' ', a.daily_unit)) as output,  ");
            SqlStr.Append(" a.effect_kmfrom, a.effect_kmto, a.daily_condition, a.daily_workers,  ");
            SqlStr.Append(" (select concat(e.category_name, ' ( ', a.category_details, ' )')) as daily_category, ");
            SqlStr.Append(" (select concat(a.daily_timestart, ' - ', a.daily_timelast, ' ', '(', a.daily_timetaken, ')')) as Time, ");
            SqlStr.Append(" a.daily_additional, a.rpt_code ");
            SqlStr.Append(" from daily_form as a, region as b, kmuj as c, section as d, category as e, work_type as f ");
            SqlStr.Append(" where daily_date >= @MulaTarikh ");
            SqlStr.Append(" and daily_date <= @AkhirTarikh ");
            SqlStr.Append(" and a.daily_section = b.region_id ");
            SqlStr.Append(" and a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" and a.daily_sec = d.section_val ");
            SqlStr.Append(" and a.daily_category = e.category_id ");
            SqlStr.Append(" and a.daily_worktype = f.id ");

            ParamTmp.Add("@MulaTarikh", MulaTarikh);
            ParamTmp.Add("@AkhirTarikh", AkhirTarikh);

            if (!string.IsNullOrEmpty(Region) && Region != "Select Region")
            {
                SqlStr.Append(" and b.region_name = @Region ");
                ParamTmp.Add("@Region", Region);
            }

            if (!string.IsNullOrEmpty(Kmuj) && Kmuj != "Select KMUJ")
            {
                SqlStr.Append(" and c.kmuj_name = @Kmuj ");
                ParamTmp.Add("@Kmuj", Kmuj);
            }

            if (!string.IsNullOrEmpty(Section) && Section != "Select Section")
            {
                SqlStr.Append(" and d.section_name = @Section ");
                ParamTmp.Add("@Section", Section);
            }

            SqlStr.Append(" order by convert(datetime, a.daily_date, 103) asc ");

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }

        public string GetFormListNormal(string Section, string SDate, string EDate)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();
            string MulaTarikh = SDate;
            string AkhirTarikh = EDate;

            SqlStr.Append(" select b.region_name, c.kmuj_name, d.section_name, (select concat('Gang ', a.daily_gang)) as Gang, ");
            SqlStr.Append(" a.daily_date,  f.work_name, a.upd_user, a.upd_date, ");
            SqlStr.Append(" (select concat(a.daily_total, ' ', a.daily_unit)) as output,  ");
            SqlStr.Append(" a.effect_kmfrom, a.effect_kmto, a.daily_condition, a.daily_workers,  ");
            SqlStr.Append(" (select concat(e.category_name, ' ( ', a.category_details, ' )')) as daily_category, ");
            SqlStr.Append(" (select concat(a.daily_timestart, ' - ', a.daily_timelast, ' ', '(', a.daily_timetaken, ')')) as Time, ");
            SqlStr.Append(" a.daily_additional, a.rpt_code ");
            SqlStr.Append(" from daily_form as a, region as b, kmuj as c, section as d, category as e, work_type as f ");
            SqlStr.Append(" where daily_date >= @MulaTarikh ");
            SqlStr.Append(" and daily_date <= @AkhirTarikh ");
            SqlStr.Append(" and a.daily_section = b.region_id ");
            SqlStr.Append(" and a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append(" and a.daily_sec = d.section_val ");
            SqlStr.Append(" and a.daily_category = e.category_id ");
            SqlStr.Append(" and a.daily_worktype = f.id ");
            SqlStr.Append(" and d.section_name = @Section ");
            SqlStr.Append(" order by daily_date desc ");

            ParamTmp.Add("@Section", Section);
            ParamTmp.Add("@MulaTarikh", MulaTarikh);
            ParamTmp.Add("@AkhirTarikh", AkhirTarikh);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }


        public string GetAllFormDetails(string RptCode)
        {
            StringBuilder SqlStr = new StringBuilder();
            Dictionary<string, Object> ParamTmp = new Dictionary<string, Object>();
            DataTable Recc = new DataTable();
            MsSql DbCon = new MsSql();
            string Salah = "";
            CommonFunc Conn = new CommonFunc();

            SqlStr.Append(" SELECT ");
            SqlStr.Append("     b.region_name, ");
            SqlStr.Append("     c.kmuj_name, ");
            SqlStr.Append("     d.section_name, ");
            SqlStr.Append("     CONCAT('Gang ', a.daily_gang) AS Gang, ");
            SqlStr.Append("     CONVERT(VARCHAR(10), CONVERT(DATETIME, a.daily_date, 103), 23) AS daily_date, ");
            SqlStr.Append("     f.work_name, ");
            SqlStr.Append("     a.upd_user, ");
            SqlStr.Append("     a.daily_total, ");
            SqlStr.Append("     a.daily_unit, ");
            SqlStr.Append("     a.effect_kmfrom, ");
            SqlStr.Append("     a.effect_kmto, ");
            SqlStr.Append("     a.effect_kmtotal, ");
            SqlStr.Append("     g.cond_name, ");
            SqlStr.Append("     h.branch_name, ");
            SqlStr.Append("     a.daily_workers, ");
            SqlStr.Append("     e.category_name, ");
            SqlStr.Append("     cd.details, ");
            SqlStr.Append("     a.daily_timestart, ");
            SqlStr.Append("     a.daily_timelast, ");
            SqlStr.Append("     a.daily_timetaken, ");
            SqlStr.Append("     a.station, ");
            SqlStr.Append("     a.station_point, ");
            SqlStr.Append("     a.daily_additional, ");
            SqlStr.Append("     a.rpt_code, ");
            SqlStr.Append("     COALESCE(NULLIF(LTRIM(RTRIM(validator.staff_name)), ''), CAST(a.validated_by AS VARCHAR(50))) AS validated_name, ");
            SqlStr.Append("     a.validated_at, ");
            SqlStr.Append("     COALESCE(NULLIF(LTRIM(RTRIM(verifier.staff_name)), ''), CAST(a.verified_by AS VARCHAR(50))) AS verifier_name, ");
            SqlStr.Append("     a.verified_at ");
            SqlStr.Append(" FROM ");
            SqlStr.Append("     daily_form AS a ");
            SqlStr.Append("     INNER JOIN region AS b ON a.daily_section = b.region_id ");
            SqlStr.Append("     INNER JOIN kmuj AS c ON a.daily_kmuj = c.kmuj_value ");
            SqlStr.Append("     INNER JOIN section AS d ON a.daily_sec = d.section_val ");
            SqlStr.Append("     INNER JOIN category AS e ON a.daily_category = e.category_id ");
            SqlStr.Append("     LEFT JOIN category_details AS cd ON a.category_details = cd.id ");
            SqlStr.Append("     INNER JOIN kerja AS f ON a.daily_worktype = f.id ");
            SqlStr.Append("     INNER JOIN condition AS g ON a.daily_condition = g.cond_id ");
            SqlStr.Append("     LEFT JOIN branch_line AS h ON a.branch_details = h.branch_id ");
            SqlStr.Append("     LEFT JOIN staff_login AS validator ON LTRIM(RTRIM(CAST(a.validated_by AS VARCHAR(50)))) = LTRIM(RTRIM(CAST(validator.staff_id AS VARCHAR(50)))) ");
            SqlStr.Append("     LEFT JOIN staff_login AS verifier ON LTRIM(RTRIM(CAST(a.verified_by AS VARCHAR(50)))) = LTRIM(RTRIM(CAST(verifier.staff_id AS VARCHAR(50)))) ");
            SqlStr.Append(" WHERE ");
            SqlStr.Append("     a.rpt_code = @RptCode ");
            SqlStr.Append(" ORDER BY ");
            SqlStr.Append("     CONVERT(DATETIME, a.daily_date, 103) DESC ");

            ParamTmp.Add("@RptCode", RptCode);

            Recc = DbCon.ExecuteReader(SqlStr.ToString(), ParamTmp, Conn.emujConn, ref Salah);
            return JsonConvert.SerializeObject(Recc, Formatting.Indented);
        }
    }
}