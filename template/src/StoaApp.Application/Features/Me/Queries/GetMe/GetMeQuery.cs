using StoaApp.Application.Abstractions;
using StoaApp.Common.Enums;
using StoaApp.Common.Results;
using Switchboard;

namespace StoaApp.Application.Features.Me.Queries.GetMe;

public sealed record GetMeQuery : IRequest<Result<MeDto>>;

public sealed record MeDto(string UserId, EnRole Role);

public sealed class GetMeQueryHandler(ICurrentUser currentUser) : IRequestHandler<GetMeQuery, Result<MeDto>>
{
    public Task<Result<MeDto>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        Result<MeDto> result = currentUser is { UserId: { } id, Role: { } role }
            ? new MeDto(id, role)
            : Error.Unauthorized("auth.signed_out", "Sign in first.");
        return Task.FromResult(result);
    }
}
