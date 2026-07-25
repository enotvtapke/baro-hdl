## Trauma HDL
Trauma is a hardware description language (HDL) for Barotrauma computer game.

There are 3 types in Trauma language:
* _Wire_
* _Wire bundle_ `{ tempOut, turbinOut }`
* _Const_

Every macro has type `Wire, Wire, ... -> { ... }`, so every macro returns value of type _Wire bundle_.

Values of type _Wire bundle_ (`{ pin }`) are implicitely casted to type _Wire_. So after `temp = Measure(...)` temp has type _Wire_, not _Wire bundle_.

We also have builtin vararg macro `Merge(...) : Wire, Wire, ... -> { out }`. This macro is used to merge several wires into a single wire.
