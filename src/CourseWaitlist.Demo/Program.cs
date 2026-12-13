using CourseWaitlist;

// Scripted walk-through: capacity 2, prerequisite CS101.
var records = new InMemoryStudentRecords();
foreach (var name in new[] { "ana", "ben", "cara", "dev", "eli" })
    records.SetCompleted(name, "CS101");
records.SetCompleted("zed");                       // no prerequisites completed

var service = new EnrollmentService(new CourseOffering("CS201", capacity: 2, prerequisites: new[] { "CS101" }), records);

void Show(string action, string message) => Console.WriteLine($"{action,-18} -> {message}");

Show("enroll ana",   service.Enroll("ana").Message);
Show("enroll ben",   service.Enroll("ben").Message);
Show("enroll cara",  service.Enroll("cara").Message);     // full -> waitlist
Show("enroll dev",   service.Enroll("dev").Message);      // waitlist #2
Show("enroll ana",   service.Enroll("ana").Message);      // duplicate
Show("enroll zed",   service.Enroll("zed").Message);      // prerequisite failure

records.SetCompleted("cara");                              // cara's record changes while she waits
Show("enroll cara", service.Enroll("cara").Message);
Show("drop ana",     service.Drop("ana").Message);        // cara skipped (ineligible), dev promoted
Show("drop ana",     service.Drop("ana").Message);        // repeated drop: reports already dropped
Show("drop ghost",   service.Drop("ghost").Message);      // unknown learner: never enrolled

var s = service.GetSnapshot();
Console.WriteLine($"\nEnrolled: {string.Join(", ", s.Enrolled)}   Waitlist: {string.Join(", ", s.Waitlist)}");
