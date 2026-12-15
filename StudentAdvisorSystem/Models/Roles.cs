namespace StudentAdvisorSystem.Models
{
    public static class Roles
    {
        public const string Student = "Student";
        public const string Advisor = "Advisor";
        public const string Admin = "Admin";

        public static readonly string[] All = { Student, Advisor, Admin };
    }

    public static class AssignmentStatus
    {
        public const string ToDo = "To Do";
        public const string InProgress = "In Progress";
        public const string InReview = "In Review";
        public const string Done = "Done";
    }

    public static class ReviewStatus
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string RevisionRequested = "Revision Requested";
    }

    public static class AppointmentStatus
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
    }
}
