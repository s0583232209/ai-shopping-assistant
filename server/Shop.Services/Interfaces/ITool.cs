using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Shop.Services.Interfaces;

public interface ITool
{
    string Name { get; }
    string Description { get; }
    object InputSchema { get; }   // handwritten JSON schema (D-12)
    Type InputType { get; }       // for the schema-sync test
    Task<object> ExecuteAsync(JsonElement input, CancellationToken ct);
 }
