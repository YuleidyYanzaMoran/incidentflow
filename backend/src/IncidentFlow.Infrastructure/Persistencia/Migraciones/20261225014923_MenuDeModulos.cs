using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IncidentFlow.Infrastructure.Persistencia.Migraciones;

/// <inheritdoc />
public partial class _20261225014923_MenuDeModulos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "icono",
            schema: "seguridad",
            table: "modulos",
            type: "character varying(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<bool>(
            name: "visible_en_menu",
            schema: "seguridad",
            table: "modulos",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        // Los módulos ya cargados reciben los mismos valores que la carga inicial da a una base nueva.
        migrationBuilder.Sql("""
            UPDATE seguridad.modulos AS m SET icono = v.icono, visible_en_menu = v.visible
            FROM (VALUES
                ('incidencias', 'incidencia', true),
                ('incidencias.asignacion', 'responsable', false),
                ('incidencias.estados', 'estados', false),
                ('panel', 'grafico', true),
                ('usuarios', 'usuarios', true),
                ('auditoria', 'registro', true),
                ('configuracion', 'ajustes', true),
                ('configuracion.modulos', 'modulos', true),
                ('configuracion.roles', 'escudo', true),
                ('configuracion.parametros', 'controles', true)
            ) AS v (codigo, icono, visible)
            WHERE m.codigo = v.codigo;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "icono",
            schema: "seguridad",
            table: "modulos");

        migrationBuilder.DropColumn(
            name: "visible_en_menu",
            schema: "seguridad",
            table: "modulos");
    }
}
