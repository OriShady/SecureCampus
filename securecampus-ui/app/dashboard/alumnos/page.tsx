"use client";

import AlumnosJefe from "../../../components/AlumnosJefe";
import SoloRoles from "../../../components/SoloRoles";

// Alumnos de la carrera: exclusivo del jefe de carrera.
export default function AlumnosPage() {
    return <SoloRoles roles={[3]}>{() => <AlumnosJefe />}</SoloRoles>;
}
