using AddressManagement.Application;
using AddressManagement.Application.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddressManagement.Api.Controllers;

[ApiController]
[Route("api/addresses")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class AddressesController(IAddressService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<AddressResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<AddressResponse>> Create(
        CreateAddressRequest request, CancellationToken cancellationToken)
    {
        var address = await service.CreateAsync(request, cancellationToken);

        SetETag(address);
        return CreatedAtAction(nameof(GetById), new { id = address.Id }, address);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<AddressResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AddressResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var address = await service.GetByIdAsync(id, cancellationToken);

        SetETag(address);
        return address;
    }

    [HttpGet]
    [ProducesResponseType<PagedResponse<AddressResponse>>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResponse<AddressResponse>>> Search(
        [FromQuery] AddressListQuery query, CancellationToken cancellationToken) =>
        await service.SearchAsync(query, cancellationToken);

    [HttpPut("{id:guid}")]
    [ProducesResponseType<AddressResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed, "application/problem+json")]
    public async Task<ActionResult<AddressResponse>> Update(
        Guid id,
        UpdateAddressRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        var address = await service.UpdateAsync(id, request, ETag.ParseIfMatch(ifMatch), cancellationToken);

        SetETag(address);
        return address;
    }

    [HttpPatch("{id:guid}")]
    [Consumes("application/merge-patch+json", "application/json")]
    [ProducesResponseType<AddressResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed, "application/problem+json")]
    public async Task<ActionResult<AddressResponse>> Patch(
        Guid id,
        PatchAddressRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        var address = await service.PatchAsync(id, request, ETag.ParseIfMatch(ifMatch), cancellationToken);

        SetETag(address);
        return address;
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed, "application/problem+json")]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        await service.DeleteAsync(id, ETag.ParseIfMatch(ifMatch), cancellationToken);
        return NoContent();
    }

    private void SetETag(AddressResponse address) =>
        Response.Headers.ETag = ETag.Format(address.RowVersion);
}
