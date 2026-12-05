using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sims.Academics;
using Sims.Identity;
using Sims.Models;

namespace Sims.Controllers;

[Authorize(Roles = Roles.Administrator)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProgramsController(IAcademicRecords records) : Controller
{
    [HttpGet]
    public IActionResult Index(string? q)
    {
        ViewData["Query"] = q;
        var programs = records.Programs();
        return View(string.IsNullOrWhiteSpace(q) ? programs : programs.Where(item =>
            item.Code.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase) || item.Name.Contains(q.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray());
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new ProgramInput());

    [HttpPost]
    public IActionResult Create(ProgramInput input) => Save(input, null);

    [HttpGet]
    public IActionResult Edit(string id)
    {
        var program = records.Programs().FirstOrDefault(item => item.Code.Equals(id, StringComparison.OrdinalIgnoreCase));
        return program is null ? NotFound() : View("Form", new ProgramInput
        {
            Code = program.Code, Name = program.Name, IsActive = program.IsActive, IsEditing = true
        });
    }

    [HttpPost]
    public IActionResult Edit([FromRoute] string id, ProgramInput input) => Save(input, id);

    [HttpGet]
    public IActionResult Delete(string id)
    {
        var program = records.Programs().FirstOrDefault(item => item.Code.Equals(id, StringComparison.OrdinalIgnoreCase));
        return program is null ? NotFound() : View("ConfirmRecordDeletion", new RecordDeletion("academic program",
            $"{program.Code} · {program.Name}", program.Code, nameof(Delete), Url.Action(nameof(Index)),
            "An academic program with students or courses cannot be deleted."));
    }

    [HttpPost, ActionName(nameof(Delete))]
    public IActionResult DeleteConfirmed([FromRoute] string id)
    {
        try
        {
            records.DeleteProgram(id);
            TempData["Message"] = "Academic program permanently deleted.";
        }
        catch (AcademicRuleException error)
        {
            TempData["Error"] = error.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Save(ProgramInput input, string? id)
    {
        var editing = id is not null;
        if (editing && !string.Equals(id, input.Code, StringComparison.OrdinalIgnoreCase))
            return BadRequest();

        if (ModelState.IsValid)
        {
            try
            {
                records.SaveProgram(new(input.Code.ToUpperInvariant(), input.Name.Trim(), input.IsActive), editing);
                TempData["Message"] = editing ? "Academic program updated." : "Academic program created.";
                return RedirectToAction(nameof(Index));
            }
            catch (AcademicRuleException error)
            {
                ModelState.AddModelError("", error.Message);
            }
        }
        input.IsEditing = editing;
        return View("Form", input);
    }
}
