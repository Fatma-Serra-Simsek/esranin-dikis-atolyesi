using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.Application.Tailoring.Templates;

public sealed record ListDesignTemplatesQuery : IQuery<Result<IReadOnlyList<GarmentTemplateDto>>>;

internal sealed class ListDesignTemplatesQueryHandler(ITemplateQueries templateQueries)
    : IQueryHandler<ListDesignTemplatesQuery, Result<IReadOnlyList<GarmentTemplateDto>>>
{
    public async Task<Result<IReadOnlyList<GarmentTemplateDto>>> Handle(
        ListDesignTemplatesQuery query,
        CancellationToken cancellationToken) =>
        Result.Success(await templateQueries.ListAsync(cancellationToken));
}

public sealed record GetDesignTemplateOptionsQuery(Guid TemplateId) : IQuery<Result<TemplateOptionsDto>>;

internal sealed class GetDesignTemplateOptionsQueryHandler(ITemplateQueries templateQueries)
    : IQueryHandler<GetDesignTemplateOptionsQuery, Result<TemplateOptionsDto>>
{
    public async Task<Result<TemplateOptionsDto>> Handle(
        GetDesignTemplateOptionsQuery query,
        CancellationToken cancellationToken)
    {
        var options = await templateQueries.GetOptionsAsync(query.TemplateId, cancellationToken);
        return options is null
            ? Result.Failure<TemplateOptionsDto>(TailoringErrors.TemplateNotFound)
            : Result.Success(options);
    }
}
