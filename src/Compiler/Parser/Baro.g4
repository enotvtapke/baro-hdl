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
    | defineVarStmt
    ;

baroImport : IMPORT path=STRING (AS alias=IDENT)? ;

const : PUB? CONST IDENT '=' NEWLINE* expr ;

macro : PUB? MACRO IDENT 
    ('[' (settings+=macroParam (',' settings+=macroParam)*)? ']')? 
    '(' (params+=macroParam (',' params+=macroParam)*)? ')' macroBody ;

macroParam : IDENT ('=' NEWLINE* expr)? ;

macroBody : '{' sep? (defineVarStmt (sep defineVarStmt)*)? sep? '}' ;

inputDecl : INPUT IDENT ;

defineVarStmt : OUTPUT? IDENT '=' NEWLINE* expr ;

expr :
    STRING                                                              # StringLiteralExpr
    | DECIMAL                                                           # IntLiteralExpr
    | reference                                                             # ReferenceExpr
    | macroCall                                                         # CallExpr
    | '(' expr ')'                                                      # ParenExpr
    | expr NEWLINE* '.' IDENT                                           # DotExpr
    | l=expr op=('*' | '/' | '%')            NEWLINE* r=expr            # MulDivModExpr
    | l=expr op=('+' | '-')                  NEWLINE* r=expr            # AddSubExpr
    | l=expr op=('==' | '!=' | '<=' | '<' | '>=' | '>') NEWLINE* r=expr # CompExpr
    | l=expr op='&&'                         NEWLINE* r=expr            # AndExpr
    | l=expr op='^^'                         NEWLINE* r=expr            # XorExpr
    | l=expr op='||'                         NEWLINE* r=expr            # OrExpr
    ;
    
reference : IDENT;

macroCall : reference ('[' (settings+=macroCallArg (',' settings+=macroCallArg)*)? ']')? '(' (args+=macroCallArg (',' args+=macroCallArg)*)? ')' ;

macroCallArg : (IDENT '=')? expr ;

sep : NEWLINE+ ;

MACRO: 'macro';
IMPORT: 'import';
AS: 'as';
CONST: 'const';
INPUT: 'input';
OUTPUT: 'output';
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
