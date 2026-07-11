using Microsoft.AspNetCore.Mvc;
using TmsApi.DTOs;
using TmsApi.Services;

namespace TmsApi.Controllers
{
    [ApiController]
    [Route("api/courses")] // ✅ Nouns in path, not verbs
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService _courseService;

        public CoursesController(ICourseService courseService)
        {
            _courseService = courseService;
        }

        // GET: api/courses - Get collection
        // ✅ GET method, returns 200 OK
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var courses = await _courseService.GetAllCoursesAsync();
            return Ok(courses); // 200 OK
        }

        // GET: api/courses/{id} - Get one
        // ✅ GET method, returns 200 OK or 404 Not Found
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var course = await _courseService.GetCourseByIdAsync(id);
            
            if (course == null)
                return NotFound(); // 404 Not Found

            return Ok(course); // 200 OK
        }

        // POST: api/courses - Create
        // ✅ POST method, returns 201 Created with Location header
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCourseRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState); // 400 Bad Request

            try
            {
                var createdCourse = await _courseService.CreateCourseAsync(request);
                
                // ✅ 201 Created with Location header pointing to new resource
                return CreatedAtAction(
                    nameof(Get), 
                    new { id = createdCourse.Id }, 
                    createdCourse
                );
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already exists"))
            {
                // ✅ 409 Conflict for business rule violation
                return Conflict(new { error = ex.Message });
            }
        }

        // POST: api/courses/{courseId}/enrollments - Nested resource
        // ✅ Nested resource: enrollments under course
        [HttpPost("{courseId:int}/enrollments")]
        public async Task<IActionResult> EnrollStudent(int courseId, [FromBody] EnrollRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState); // 400 Bad Request

            try
            {
                var result = await _courseService.EnrollStudentAsync(courseId, request.StudentId);
                
                if (!result)
                    return NotFound($"Course or Student not found"); // 404 Not Found

                // ✅ 201 Created with Location header
                return CreatedAtAction(
                    nameof(Get), 
                    new { id = courseId }, 
                    new { message = "Student enrolled successfully" }
                );
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("full"))
            {
                // ✅ 409 Conflict for business rule: course is full
                return Conflict(new { error = ex.Message });
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already enrolled"))
            {
                // ✅ 409 Conflict for business rule: duplicate enrollment
                return Conflict(new { error = ex.Message });
            }
        }
    }
}