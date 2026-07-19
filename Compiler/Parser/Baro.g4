grammar Baro;

baro : macro* EOF;

macro : MACRO IDENT '(' (IDENT (',' IDENT)*)? ')';

MACRO: 'macro';

LINE_COMMENT : '//' (~[\r\n])* -> skip;
WS : [ \n\r\t]+ -> skip;

IDENT: [A-Za-z_][a-zA-Z_0-9]* ;
//UIDENT: [A-Z][a-zA-Z_0-9]* ;
//LIDENT: [a-z][a-zA-Z_0-9]* ;
DECIMAL: [0-9]+ ;
STRING: '"'(~["])*'"';
