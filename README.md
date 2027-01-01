# Baro HDL

Baro is a small hardware description language and its compiler. A program describes a signal-processing circuit with
expressions and macros; the compiler evaluates everything it can at compile time and turns what remains into a netlist
of components and wires, placed and ready to load into the circuit editor of the game
[Barotrauma](https://barotraumagame.com/).

```
const REACTOR_MAX_POWER = 4000
const OVERVOLTAGE = 1.0
const FISSION_PER_TURBINE = 75

input reactor_load
input reactor_fuel

turbine = Multiply[ClampMax = 100](reactor_load, OVERVOLTAGE * 100.0 / REACTOR_MAX_POWER)

{
    set_turbineoutput: turbine,
    set_fissionrate: turbine * FISSION_PER_TURBINE / reactor_fuel
}
```

![The circuit generated from the program above, opened in the game](docs/simple-reactor-circuit.png)

*The circuit box the compiler produced from this program, a controller that makes a nuclear reactor follow its load,
opened in the game. Nothing in it was placed or wired by hand.*

## Why a compiler

Submarines in Barotrauma are automated with circuits: a few dozen kinds of components (adders, comparators, memory
cells, delays, relays, regular expression matchers) joined by wires that carry string signals. Circuits are built by
dragging components and wires around an editor. Nothing can be named, parameterised or reused.

Baro replaces the editor with a language. Abstractions exist only in the source: the game receives a finished circuit and
never learns that it was written with macros.

A circuit is also hard to pass on. Players usually share one as a screenshot, and whoever wants it rebuilds it
component by component and wire by wire. A Baro program is text: it can be posted, copied, compared and improved like
any other source code.

## What is interesting about it

* **Partial evaluation is the heart of the compiler.** A value is either *static* (a number, string, boolean, struct or
  macro, known at compile time) or a *signal* (a wire in the running circuit). The evaluator runs the program, folds
  every static computation, expands every macro call and leaves a residual program in A-normal form that contains only
  operations on signals. There is no separate inliner or constant folder.
* **Macros are first-class closures.** They can be passed to other macros, returned from them and stored in structs,
  and they capture wires and static values from the scope they were defined in. All of that is resolved at compile time
  and costs no components.
* **Compile-time and run-time parameters are distinct.** `macro debounced[seconds](signal)` takes settings in `[]`,
  which must be static, and wires in `()`. Passing a signal where a setting is expected is a compile error.
* **A netlist intermediate representation and a real backend.** Operators and literals are lowered to components, the
  result is translated to a netlist, checked against the limits of the target, placed in columns by signal depth and
  written out in the game's own save format.
* **Diagnostics point at the source.** Errors carry spans, are rendered with the offending line, and are values inside
  the evaluator, so one mistake does not hide the next or trigger a cascade.
* **Every stage can be inspected and is tested through its output.** The compiler can stop after any stage and print
  the program as it stands; the test suite is made of source files with expected output, in the style of rustc's UI
  tests.

## A tour of the language

```
import "/lib.baro"                                // brings in `pub macro Average(a, b) = (a + b) / 2`

const MARGIN = 2 * 250                           // folded at compile time

macro above(limit) {
    macro check(value) = value > limit           // closes over a wire
    check                                        // a macro is a value
}

macro any(check, a, b) = check(a) || check(b)    // a macro taking a macro

macro debounced[seconds = 1](signal) = Delay[Delay = seconds, ResetWhenDifferentSignalReceived = true](signal)

input reactor
input turbine
input limit

critical = any((value) = value > limit, reactor, turbine)    // a lambda: a macro without a name
gate = Relay[IsOn = false](signal_in1 = Average(reactor, turbine), set_state = critical)

{
    alarm: debounced[seconds = 3](critical),
    warning: any(above(limit - MARGIN), reactor, turbine),
    reading: gate.signal_out1
}
```

* `input` declares an input of the circuit; the struct at the end of the program lists its outputs.
* Components of the game (`Delay`, `Relay`, `Adder`, `Memory` and 31 others) are built-in macros. Their editable
  properties are settings, their input pins are parameters, and a component with several outputs is used through
  `.pin`.
* Arguments can be positional or named, and parameters can have defaults.
* A string is written in double quotes with the escapes `\"`, `\\`, `\n`, `\t` and `\r`. A raw string, `r"(\d+)"`,
  has no escapes and suits regular expressions; a double quote inside it is written twice: `r"say ""hi"""`.
* `Merge(a, b)` wires two to five signals to the same pin, the way several wires on one pin do in the game. It is a
  built-in macro that uses no component; when two of its signals arrive in the same tick, the pin sees both.
* A lambda is a macro written where it is used: `(value) = value > limit`, or `(value) { ... }` with a block as its
  body.
* Arithmetic, comparison and logic operators work on static values and on signals alike; on signals they become
  components.
* Blocks are expressions with their own scope; constants and macros defined in a block can refer to each other in any
  order.
* `import` makes the `pub` definitions of another module visible. Modules are grouped into packages, described in
  [Packages and the standard library](#packages-and-the-standard-library).

This program compiles to 13 components. The macros `above`, `any`, `debounced` and `Average`, the lambda, the constant
`MARGIN` and the closure returned by `above` leave no trace in the circuit.

## Packages and the standard library

A module is a `.baro` file. A package is a folder of modules and is named after the folder. A source root is a folder
of packages:

```
libs/                  a source root
    control/           the package `control`
        range.baro
        alarms/
            band.baro
```

`range.baro` offers a constant and a macro:

```
pub const DEFAULT_MARGIN = 100

pub macro Between(value, low, high) = value >= low && value <= high
```

`alarms/band.baro` builds on it:

```
import "/range.baro"

macro bounds(target, margin) = { low: target - margin, high: target + margin }

pub macro Near[margin = DEFAULT_MARGIN](value, target) {
    band = bounds(target, margin)
    Between(value, band.low, band.high)
}
```

A program outside the package, compiled with `--source-roots libs`, uses it:

```
import "control/alarms/band.baro"

input depth

{ on_course: Near[margin = 50](depth, 2000) }
```

* **Import paths.** `"control/alarms/band.baro"` begins with the name of a package and continues with the path of a
  module inside it. `"/range.baro"` begins with a slash and names a module of the importing module's own package,
  counted from the package folder. A path cannot be relative to the importing file or contain `..`.
* **Visibility.** An import brings in the `pub` constants and macros of the imported module and nothing else. `bounds`
  is private to `band.baro`. `Between` is not visible in the program either, because imports are not passed on: the
  program would have to import `range.baro` itself.
* **Aliases.** `import "control/alarms/band.baro" as band` also names the module, so that its members can be written
  as `band.Near`. When two imported modules define the same public name, the bare name is ambiguous and the alias
  says which one is meant.
* **Name lookup.** A name is looked up among the local definitions, then the definitions of the module, then its
  imports, then the built-in macros. A module's own definition therefore hides an imported one, and an imported one
  hides a built-in.
* **Errors.** A module that does not exist, an unknown package, a package found in more than one source root and a
  circular import are reported at the `import` that caused them.

Packages are looked up by name in the source roots, which the command line compiler takes from `--source-roots`. A
compiled file that lies inside a package of a source root is a module of that package. Any other compiled file is a
module of a package made of its own folder, so its `"/..."` imports are counted from that folder.

### Standard library

The standard library is the package `std`. It is written in Baro and is not built into the compiler: it is found
through a source root like any other package. In this repository that source root is
[src/ProgrammableCircuitBox/Content/Baro](src/ProgrammableCircuitBox/Content/Baro).

```
import "std/reactor.baro"

input reactor_load
input reactor_fuel

SimpleReactor[max_power = 4000](reactor_load, reactor_fuel)
```

```
dotnet run --project src/Compiler.Cli -- reactor.baro --source-roots src/ProgrammableCircuitBox/Content/Baro
```

| Module | Macro | What it builds |
|---|---|---|
| `std/reactor.baro` | `SimpleReactor[max_power, overvoltage = 1.0](load, fuel)` | turbine output and fission rate that match the load; outputs `set_turbineoutput` and `set_fissionrate` |

## How the compiler works

The front end and the lowerings are passes over one immutable IR. After the last pass the program is a flat list of
component instantiations, which is translated to a netlist and handed to the backend.

| Stage | What it does |
|---|---|
| Parse | ANTLR 4 grammar; the parse tree is translated to IR records |
| ResolveImports | loads imported modules, reports missing and circular imports |
| ResolveVariables | binds every name to a symbol; lexical scopes, shadowing, visibility across modules |
| PartialEvaluation | evaluates static values, expands macros, emits the residual program in A-normal form |
| MergeAliases | a variable that only names another signal is replaced by that signal, which closes feedback loops |
| ReifyBinOps | operators on signals become component instantiations |
| ReifyLiterals | literals used as signals become memory components |
| CheckOutputSelection | a component with several outputs must have one selected |
| Netlist translation | component instantiations become components, pins and wires |
| Circuit box limits | at most 64 components, 10 inputs, 10 outputs and 5 wires per pin |
| Layout | columns by longest path from the inputs, constants next to their consumers |
| Emission | an item assembly in the game's XML save format |

The stages are shown below on a program with a macro and three comparisons:

```
macro between(value, low, high) = value >= low && value <= high

input temperature
input limit

{
    overheated: temperature > limit,
    normal: between(temperature, 1000, limit)
}
```

After partial evaluation (`--stop-after=PartialEvaluation`). The macro `between` is gone and every operation on a signal
has a name:

```
input temperature
input limit

tmp1 = temperature > limit
tmp2 = temperature >= 1000
tmp3 = temperature <= limit
tmp4 = tmp2 && tmp3
{ overheated: tmp1, normal: tmp4 }
```

After the lowerings (`--emit=ir`). There is no component for `>=` or `<=`, so each becomes a `Greater` whose outputs are
inverted through its settings. The constant needs no component either: it becomes the fixed first value of its
comparison, and that input is left unconnected:

```
input temperature
input limit

tmp1 = Greater(temperature, limit)
tmp2 = Greater[0.0, "0", "1", 200, 1000, ""](_, temperature)
tmp3 = Greater[0.0, "0", "1", 200, "", ""](temperature, limit)
tmp4 = And(tmp2, tmp3)
{ overheated: tmp1, normal: tmp4 }
```

As a netlist (`--emit=netlist`):

```
input temperature
input limit

output overheated
output normal

Greater#0
Greater#1[TimeFrame="0", Output="0", FalseOutput="1", MaxOutputLength="200", Value1="1000", Value2=""]
Greater#2[TimeFrame="0", Output="0", FalseOutput="1", MaxOutputLength="200", Value1="", Value2=""]
And#3

temperature -> Greater#0.signal_in1
limit -> Greater#0.signal_in2
temperature -> Greater#1.signal_in2
temperature -> Greater#2.signal_in1
limit -> Greater#2.signal_in2
Greater#1.signal_out -> And#3.signal_in1
Greater#2.signal_out -> And#3.signal_in2
Greater#0.signal_out -> overheated
And#3.signal_out -> normal
```

A diagnostic, for a program `examples/bad.baro` that uses a signal as a setting and compares a signal with a string.
A location names the package, which for a compiled file is its folder, and the module inside it:

```
Error: Setting 'Delay' must be static, but its value is a signal
At examples/bad.baro:2:24
2 | { alarm: Delay[Delay = temperature](temperature > "hot") }
                           ^^^^^^^^^^^

Error: Unsupported operand types
At examples/bad.baro:2:37
2 | { alarm: Delay[Delay = temperature](temperature > "hot") }
                                        ^^^^^^^^^^^^^^^^^^^
```

## Usage

The compiler is written in C# and needs the .NET 10 SDK.

```
dotnet run --project src/Compiler.Cli -- alarm.baro -o alarm.xml
```

| Option | Effect |
|---|---|
| `-o, --output <file>` | write the result to a file instead of standard output |
| `--emit <ir\|netlist\|assembly>` | what to produce after all stages; `assembly` is the default |
| `--stop-after <stage>` | stop after a stage and print the IR as of that stage |
| `--print-after-all` | print the IR after every stage |
| `--ids` | show symbol ids next to names in printed IR |
| `--recursion-limit <depth>` | maximum nesting depth of macro calls, 128 by default |
| `--expansion-limit <calls>` | maximum number of macro calls expanded in one compilation, 100000 by default |
| `--source-roots <folder>...` | folders that contain packages; each subfolder is a package that imports can name |

To load the result into the game, open the submarine editor and drag the `.xml` file onto the game window, or copy its
contents and choose "Paste Assembly" in the menu opened with Shift + right click. Inputs and outputs take the pins of
the circuit box in the order they are written, starting from `signal_in0` and `signal_out0`, and are labelled with
their names from the source.

## Programmable Circuit Box mod

`src/ProgrammableCircuitBox` is a Barotrauma mod that puts the compiler into the game. It adds the Programmable Circuit
Box, an item fabricated from the same materials as a circuit box, with two windows:

* **Compiler**: a program editor, a terminal with the compiler output, a Compile button and a slot for up to 63 FPGA
  circuits.
* **Circuit**: the ordinary circuit box editor.

Compile replaces the whole circuit with the one built from the program, so changes made by hand in the Circuit window
last until the next compilation. FPGA circuits stay in the slot and are not consumed: a program compiles only if the
slot holds one FPGA per component, and a compiled circuit stops passing signals while the slot holds fewer than it
needs.

The mod also adds the Large Programmable Circuit Box, for circuits that do not fit into 64 components. It holds up to
1024 components and 5120 wires between them, has 16 inputs and 16 outputs, has no FPGA slot and compiles without FPGA
circuits. It cannot be fabricated; it is placed in the submarine editor.

A box has two locks, both set in the submarine editor. Every box is locked by default, as a vanilla circuit box can
be: its circuit can only be viewed, and compiling is the way to change it. A compilation-locked box cannot be compiled
either, and its circuit runs without FPGA circuits.

A program in a box can import packages that the mods enabled on the server provide: the `Baro` folder of every
enabled mod is a source root, so `LocalMods/MyLibrary/Baro/geometry/vector.baro` is imported as
`"geometry/vector.baro"`. The mod's own `Baro` folder holds the [standard library](#standard-library), so `std` can be
imported in every box. The program is the only module of its own package, so `"/..."` imports find nothing there.

A submarine built with programmable boxes can be published without requiring the mod. The console command
`converttovanilla`, run in the submarine editor, saves a copy of the saved submarine named `<name> Vanilla` in which
every Programmable Circuit Box is an ordinary circuit box holding the same circuit. The copy keeps no program text, so
the original stays the one to edit.

The mod is a client and server plugin for the game's own plugin system (game version 1.15.40 or newer). The server
compiles and rebuilds the circuit; in single player the client does. Every player needs the mod, because the game does
not download code mods from servers.

Building the mod needs an installed game. The build reads the game's assemblies from `BarotraumaDir`, which defaults to
the Steam folder on Linux:

```
dotnet build -c Release src/ProgrammableCircuitBox/Client -p:Deploy=true
dotnet build -c Release src/ProgrammableCircuitBox/Server -p:Deploy=true
```

`-p:Deploy=true` copies the finished package to `LocalMods/ProgrammableCircuitBox` in the game folder, where the game
lists it under Mods and can publish it to the Workshop; without it the package is assembled in
`src/ProgrammableCircuitBox/bin`. Pass `-p:BarotraumaDir=<game folder>` if the game is installed elsewhere. Debug
builds add `pcb_*` console commands for exercising a box without the user interface.

## Tests

```
dotnet test
```

Most tests are golden tests: a `.baro` source file under `tests/Compiler.UnitTests/TestData/Ui` next to the expected
standard output or standard error. A leading comment selects compiler flags (`// compile-flags: --stop-after=Parse`) or
marks a program that must be rejected (`// check-fail`). Running the tests with `BARO_BLESS=1` rewrites the expected
files from the actual output.

## Repository layout

```
src/Compiler
    Parser         grammar and translation of the parse tree to IR
    Ir             IR nodes and symbols
    Lowerings      name resolution, partial evaluation, lowerings, checks, IR printer
    Pipeline       passes and their order
    Netlist        netlist model, translation from IR, printer
    Target         circuit box limits, layout, item assembly writer
    Diagnostics    diagnostics and their rendering
    Compilation.cs      the entry point: compiles a file or program text
src/Compiler.Cli
    BaroDriver.cs  runs the pipeline and the backend on files
    BaroCli.cs     command line
src/ProgrammableCircuitBox
    Shared         item component, circuit wiping and assembly, FPGA rules, network messages
    Client         compiler window and client side of the networking
    Server         request handling and circuit events for clients
    Content        item, texts and package files of the mod
tests/Compiler.UnitTests
```
