"use client";

import ProfesoresJefe from "../../../components/ProfesoresJefe";
import SoloRoles from "../../../components/SoloRoles";

// Alta y baja de profesores: exclusivo del jefe de carrera.
export default function ProfesoresPage() {
    return <SoloRoles roles={[3]}>{() => <ProfesoresJefe />}</SoloRoles>;
}
