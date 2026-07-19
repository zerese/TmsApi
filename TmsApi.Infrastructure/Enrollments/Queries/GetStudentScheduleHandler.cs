using MediatR;
using Microsoft.EntityFrameworkCore;
using TmsApi.Application.Enrollments.Queries;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Infrastructure.Enrollments.Queries;

public class GetStudentScheduleHandler : IRequestHandler<GetStudentScheduleQuery, ScheduleDto>
{
    private readonly TmsDbContext _context;

    public GetStudentScheduleHandler(TmsDbContext context)
    {
        _context = context;
    }

    public async Task<ScheduleDto> Handle(GetStudentScheduleQuery query, CancellationToken ct)
    {
        var enrollments = await _context.Enrollments
            .Where(e => e.StudentId == query.StudentId)
            .Include(e => e.Course)
            .ToListAsync(ct);

        var items = enrollments.Select(e => new ScheduleItemDto(
            e.Course.Code,
            e.Course.Title,
            "TBD"
        )).ToList();

        return new ScheduleDto(query.StudentId, items);
    }
}