// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Localization;

namespace ForeverAtlas.Today.Advice;

/// <summary>Writes a note as its English sentence only, for stamps that must not change when a sentence gets a key.</summary>
internal sealed class NoteTextJsonConverter : JsonConverter<EvidenceNote>
{
    public override EvidenceNote Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException();

    public override void Write(Utf8JsonWriter writer, EvidenceNote value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Text);
}
