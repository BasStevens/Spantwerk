using System;
using System.Collections.Generic;
using VakwerkFBD.Core.Model;

namespace VakwerkFBD.Core.Project;

public record Family(string Name, IReadOnlyList<(string Param, double[] Values)> Space, Func<IReadOnlyDictionary<string, double>, Truss> Build);
