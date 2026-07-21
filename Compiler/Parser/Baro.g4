grammar Baro;

baroModule : (baroImport NEWLINE)* (const NEWLINE | macro NEWLINE)* (inputDeclStmt NEWLINE)* (varDefStmt NEWLINE)* EOF;

baroImport : IMPORT path=STRING (AS alias=IDENT)?;

const : PUB? CONST IDENT '=' expr ;

macro : PUB? MACRO IDENT '(' (macroParam (',' macroParam)*)? ')' block;

macroParam : IDENT ('=' expr)? ;
macroArg : ((IDENT | IDENT) '=')? expr ;
macroConstArg : (IDENT '=')? expr ;

block : '{' (varDefStmt NEWLINE)* '}' ;

expr :
    primary                                        # PrimaryExpr
    | macroCall                                    # CallExpr
    | '(' expr ')'                                 # ParenExpr
    | IDENT '.' IDENT                            # WireAccessExpr
    | IDENT '.' IDENT                            # ModuleAccessExpr
    | expr op=('*' | '/' | '%') expr               # MulDivModExpr
    | expr op=('+' | '-') expr                     # AddSubExpr
    | expr op=('==' | '!=' | '<=' | '<' | '>=' | '>') expr # CompExpr
    | expr op='&&' expr                            # AndExpr
    | expr op='^^' expr                            # XorExpr
    | expr op='||' expr                            # OrExpr
    ;
    
macroCall : IDENT ('[' (macroConstArg (',' macroConstArg)*)? ']')? '(' (macroArg (',' macroArg)*)? ')' ;

primary : STRING | DECIMAL | IDENT | IDENT ;

varDefStmt : OUTPUT? IDENT '=' expr ;

inputDeclStmt : INPUT IDENT;

MACRO: 'macro';
IMPORT: 'import';
AS: 'as';
CONST: 'const';
INPUT: 'input';
OUTPUT: 'output';
PUB: 'pub';

NEWLINE : ';' ; 
LINE_COMMENT : '//' (~[\r\n])* -> skip;
WS : [ \n\r\t]+ -> skip;

IDENT: [A-Za-z_][a-zA-Z_0-9]* ;
//UIDENT: [A-Z][a-zA-Z_0-9]* ;
//LIDENT: [a-z][a-zA-Z_0-9]* ;
DECIMAL: [0-9]+ ;
STRING: '"'(~["])*'"';
