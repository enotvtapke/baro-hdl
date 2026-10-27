## Baro HDL
Baro is a hardware description language (HDL) for Barotrauma computer game.

### Types

This section is outdated and will be reworked.

There are 3 types in Baro language:
* _Wire_
* _Wire bundle_ `{ tempOut, turbinOut }`
* _Const_

Every macro has type `Wire, Wire, ... -> { ... }`, so every macro returns value of type _Wire bundle_.

Values of type _Wire bundle_ (`{ pin }`) are implicitely casted to type _Wire_. So after `temp = Measure(...)` temp has type _Wire_, not _Wire bundle_.

We also have builtin vararg macro `Merge(...) : Wire, Wire, ... -> { out }`. This macro is used to merge several wires into a single wire.

### First class structs

I am planning to add structs to baro language. At first, only struct literals, but when types will be added also struct
declarations. Structs can only contain wires. Basically, struct is a map of wires. Every entry in struct should have a name.

Structs will have the following syntax:
{ field1Name: field1Value, field2Name: field2Value, ... }

Structs can have no fields. In this case we will call struct a unit. Units can be used for macros that do not return any value.

When fieldValue is variable reference, corresponding fieldName can be omitted. In this case field name is a variable name.

### First class blocks

I am planning to add blocks to baro language. Block is a list of baro nodes, where last node is an expressions and all 
other nodes are statements. Blocks are used as bodies of macros inside compiler. When macros are inlided, each call to macro 
is replaced by block. Blocks can also be used by the user for scoping. Blocks can be nested. Block is an expression and not
statement. There is no order on statements inside block, because wires and components work in parallel.

Blocks have the following syntax:
{
    stmt
    ...
    stmt
    expr
}

Statements are newline separated, all other withespaces are ignored. User can omit the last expr in block. In this case
unit expression ('{}') is added at the end of the block impicitely.

### Macro substitution

Each call to macro is replaced with block. Substituted block starts with variable declarations, where each variable declares
a parameter of the call, then follow statements and expression from the body of the macro. Expression is a return value of 
the function. Baro does not have return keyword because it not needed.

### Side effects

In Barotrauma there is only a single component with side effect: Wifi. Every usage of Wifi component in imported library should 
be reported in logs to make side effect visible for the user. Or another way to make it visible should be proposed.

### + overloading without types

Plus operation between dynamic and static value is determined by second operand type. It will be Adder if both operands 
are dynamics. User can use Concatenation or Adder explicitely to tell compiler what operation to use. It will be fixed using
types.

Maybe I should temporary disable + overloading. Or at least add different operand for string concatenation.