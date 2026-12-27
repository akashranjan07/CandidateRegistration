namespace CourseRegistration.Core;

public interface ICourseRegistrationService
{
    EnrollmentResult Enroll(string? learnerId);
    DropResult Drop(string? learnerId);
    CourseStatus GetStatus();
}
