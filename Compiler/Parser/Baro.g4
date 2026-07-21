grammar Baro;

@lexer::members {
    int _depth = 0;
}

baroModule
    : sep? (topLevel (sep topLevel)*)? sep? EOF
    ;

topLevel
    : baroImport # ImportTopLevel
    | const# ConstTopLevel
    | macro# MacroTopLevel
    | inputDecl# InputTopLevel
    | varDefStmt# VarDefTopLevel
    ;

baroImport : IMPORT path=STRING (AS alias=IDENT)? ;

const : PUB? CONST IDENT '=' NEWLINE* expr ;

macro : PUB? MACRO IDENT '(' (macroParam (',' macroParam)*)? ')' macroBody ;

inputDecl : INPUT IDENT ;

macroParam : IDENT ('=' NEWLINE* expr)? ;

macroBody : '{' sep? (varDefStmt (sep varDefStmt)*)? sep? '}' ;

macroCallArg : (IDENT '=')? expr ;

macroCallConstArg : (IDENT '=')? expr ;

expr :
    primary                                                          # PrimaryExpr
    | macroCall                                                      # CallExpr
    | '(' expr ')'                                                   # ParenExpr
    | expr NEWLINE* '.' IDENT                                        # DotExpr
    | expr op=('*' | '/' | '%')            NEWLINE* expr             # MulDivModExpr
    | expr op=('+' | '-')                  NEWLINE* expr             # AddSubExpr
    | expr op=('==' | '!=' | '<=' | '<' | '>=' | '>') NEWLINE* expr  # CompExpr
    | expr op='&&'                         NEWLINE* expr             # AndExpr
    | expr op='^^'                         NEWLINE* expr             # XorExpr
    | expr op='||'                         NEWLINE* expr             # OrExpr
    ;

macroCall : IDENT ('[' (macroCallConstArg (',' macroCallConstArg)*)? ']')? '(' (macroCallArg (',' macroCallArg)*)? ')' ;

primary : STRING | DECIMAL | IDENT ;

varDefStmt : OUTPUT? IDENT '=' NEWLINE* expr ;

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
STRING: '"' (~["])* '"' ;
