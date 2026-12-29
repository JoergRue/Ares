/*
 Copyright (c) 2026 [Joerg Ruedenauer]

 This file is part of Ares.

 Ares is free software; you can redistribute it and/or modify
 it under the terms of the GNU General Public License as published by
 the Free Software Foundation; either version 2 of the License, or
 (at your option) any later version.

 Ares is distributed in the hope that it will be useful,
 but WITHOUT ANY WARRANTY; without even the implied warranty of
 MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 GNU General Public License for more details.

 You should have received a copy of the GNU General Public License
 along with Ares; if not, write to the Free Software
 Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA
 */
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Ares.Players.Web
{
    /// <summary>
    /// The REST endpoints and the event stream (see WebApi.md).
    /// </summary>
    static class WebApi
    {
        public static void Map(WebApplication app, WebNetwork network, CancellationToken serverStopping)
        {
            INetworkClient client = network.Client;
            var api = app.MapGroup("/api");

            api.MapGet("/state", () => Results.Content(network.GetStateJson(), "application/json; charset=utf-8"))
                .Produces<PlayerState>().WithName("GetState");

            api.MapGet("/events", (HttpContext context) =>
                TypedResults.ServerSentEvents(network.Subscribe(context, serverStopping)))
                .WithName("GetEvents");

            api.MapPost("/keys/{key:int}", (int key) =>
            {
                if (key <= 0 || key > 255)
                    return Results.BadRequest();
                client.KeyReceived(key);
                return Results.NoContent();
            }).WithName("PressKey");

            api.MapPost("/stop", () => PressKey(client, Ares.Data.Keys.Escape)).WithName("Stop");
            api.MapPost("/previous", () => PressKey(client, Ares.Data.Keys.Left)).WithName("Previous");
            api.MapPost("/next", () => PressKey(client, Ares.Data.Keys.Right)).WithName("Next");

            api.MapPut("/repeat", (ValueRequest<bool> request) =>
            {
                client.SetMusicRepeat(request.Value);
                return Results.NoContent();
            }).WithName("SetRepeat");

            api.MapPut("/volume/{target}", (String target, ValueRequest<int> request) =>
            {
                Ares.Playing.VolumeTarget volumeTarget;
                switch (target)
                {
                    case "overall":
                        volumeTarget = Ares.Playing.VolumeTarget.Both;
                        break;
                    case "music":
                        volumeTarget = Ares.Playing.VolumeTarget.Music;
                        break;
                    case "sounds":
                        volumeTarget = Ares.Playing.VolumeTarget.Sounds;
                        break;
                    default:
                        return Results.NotFound();
                }
                if (request.Value < 0 || request.Value > 100)
                    return Results.BadRequest();
                client.VolumeReceived(volumeTarget, request.Value);
                // not every host reports volume changes back; tell the other controllers
                network.InformClientOfVolume(volumeTarget, request.Value);
                return Results.NoContent();
            }).WithName("SetVolume");

            api.MapPut("/activeMode", (ValueRequest<String> request) =>
            {
                if (String.IsNullOrEmpty(request.Value) || !network.HasMode(request.Value))
                    return Results.NotFound();
                client.ChangeMode(request.Value);
                return Results.NoContent();
            }).WithName("SetActiveMode");

            api.MapPost("/elements/{id:int}/switch", (int id) =>
            {
                if (!network.HasModeElement(id))
                    return Results.NotFound();
                client.SwitchElement(id);
                return Results.NoContent();
            }).WithName("SwitchElement");

            api.MapPost("/music/{id:int}/play", (int id) =>
            {
                if (!network.HasMusicTitle(id))
                    return Results.NotFound();
                client.PlayOtherMusic(id);
                return Results.NoContent();
            }).WithName("PlayMusic");

            api.MapPut("/tags/combination", (ValueRequest<TagCombination> request) =>
            {
                client.SetTagCategoryCombination(WebNetwork.FromApi(request.Value));
                return Results.NoContent();
            }).WithName("SetTagCombination");

            api.MapPut("/tags/fading", (TagFadingRequest request) =>
            {
                if (request.Time < 0)
                    return Results.BadRequest();
                client.SetMusicTagsFading(request.Time, request.OnlyOnChange);
                return Results.NoContent();
            }).WithName("SetTagFading");

            api.MapPut("/tags/{id:int}", (int id, ValueRequest<bool> request) =>
            {
                int category = network.GetTagCategory(id);
                if (category == -1)
                    return Results.NotFound();
                client.SwitchTag(category, id, request.Value);
                return Results.NoContent();
            }).WithName("SwitchTag");

            api.MapDelete("/tags", () =>
            {
                client.DeactivateAllTags();
                return Results.NoContent();
            }).WithName("RemoveAllTags");

            api.MapPut("/musicOnAllSpeakers", (ValueRequest<bool> request) =>
            {
                client.SetPlayMusicOnAllSpeakers(request.Value);
                return Results.NoContent();
            }).WithName("SetMusicOnAllSpeakers");

            api.MapPut("/previousNextFading", (FadingRequest request) =>
            {
                if (request.Time < 0)
                    return Results.BadRequest();
                client.SetFadingOnPreviousNext((int)request.Mode, request.Time);
                return Results.NoContent();
            }).WithName("SetPreviousNextFading");

            api.MapGet("/projects", () => TypedResults.Ok(new ProjectList { Files = GetProjectFiles(client) }))
                .WithName("GetProjects");

            api.MapPut("/project", (ValueRequest<String> request) =>
            {
                // only file names from the list: no paths from the network
                if (String.IsNullOrEmpty(request.Value) || !GetProjectFiles(client).Contains(request.Value))
                    return Results.NotFound();
                client.ProjectShallChange(request.Value);
                return Results.NoContent();
            }).WithName("OpenProject");
        }

        private static IResult PressKey(INetworkClient client, Ares.Data.Keys key)
        {
            client.KeyReceived((int)key);
            return Results.NoContent();
        }

        private static List<String> GetProjectFiles(INetworkClient client)
        {
            var files = new List<String>();
            try
            {
                String directory = client.GetProjectsDirectory();
                if (!String.IsNullOrEmpty(directory) && System.IO.Directory.Exists(directory))
                {
                    files.AddRange(System.IO.Directory.GetFiles(directory, "*.ares").Select(System.IO.Path.GetFileName));
                    files.AddRange(System.IO.Directory.GetFiles(directory, "*.apkg").Select(System.IO.Path.GetFileName));
                }
            }
            catch (Exception e)
            {
                Messages.AddMessage(MessageType.Warning, e.Message);
            }
            files.Sort(StringComparer.CurrentCultureIgnoreCase);
            return files;
        }
    }
}
