grammar Baro;

@lexer::members {
    int _depth = 0;
}

baroModule
    : sep? (topLevel (sep topLevel)*)? sep? EOF
    ;

topLevel
    : baroImport
    | const
    | macro
    | inputDecl
    | stmt
    ;

baroImport : IMPORT path=STRING (AS alias=IDENT)? ;

const : PUB? CONST IDENT '=' NEWLINE* expr ;

macro : PUB? MACRO IDENT 
    ('[' (settings+=macroParam (',' settings+=macroParam)*)? ']')? 
    '(' (params+=macroParam (',' params+=macroParam)*)? ')' macroBody ;

macroParam : IDENT ('=' NEWLINE* expr)? ;

macroBody : '{' sep? (stmt (sep stmt)*)? sep? '}' ;

inputDecl : INPUT IDENT ;

stmt 
    : OUTPUT? IDENT '=' NEWLINE* expr        # DefineVarStmt
    | OUTPUT? VAR IDENT ('=' NEWLINE* expr)? # DeclareVarStmt
    ;

expr 
    : STRING                                                            # StringLiteralExpr
    | DECIMAL                                                           # IntLiteralExpr
    | IDENT                                                             # ReferenceExpr
    | expr macroCallArgs                                                # CallExpr
    | '(' expr ')'                                                      # ParenExpr
    | expr NEWLINE* '.' IDENT                                           # DotExpr
    | l=expr op=('*' | '/' | '%')            NEWLINE* r=expr            # MulDivModExpr
    | l=expr op=('+' | '-')                  NEWLINE* r=expr            # AddSubExpr
    | l=expr op=('==' | '!=' | '<=' | '<' | '>=' | '>') NEWLINE* r=expr # CompExpr
    | l=expr op='&&'                         NEWLINE* r=expr            # AndExpr
    | l=expr op='^^'                         NEWLINE* r=expr            # XorExpr
    | l=expr op='||'                         NEWLINE* r=expr            # OrExpr
    ;

macroCallArgs : ('[' (settings+=macroCallArg (',' settings+=macroCallArg)*)? ']')? '(' (args+=macroCallArg (',' args+=macroCallArg)*)? ')' ;

macroCallArg : (IDENT '=')? expr ;

sep : NEWLINE+ ;

MACRO: 'macro';
IMPORT: 'import';
AS: 'as';
CONST: 'const';
INPUT: 'input';
OUTPUT: 'output';
VAR: 'var';
PUB: 'pub';

LPAREN : '(' { _depth++; } ;
RPAREN : ')' { _depth--; } ;
LBRACK : '[' { _depth++; } ;
RBRACK : ']' { _depth--; } ;

NEWLINE : ( [ \t]* ('\r'? '\n') )+ { if (_depth > 0) Skip(); } ;
LINE_COMMENT : '//' ~[\r\n]* -> skip ;
WS : [ \t]+ -> skip ;

IDENT: [A-Za-z_][a-zA-Z_0-9]* ;
DECIMAL: [0-9]+ ;
// TODO add escaping
STRING: '"' (~["])* '"' ;
