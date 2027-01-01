import { createBrowserRouter, Navigate } from "react-router-dom";
import { AppLayout } from "../layouts/AppLayout";
import { SchedulePage } from "../pages/SchedulePage";
import { LoginPage } from "../pages/LoginPage";
import { RegisterPage } from "../pages/RegisterPage";
import { RequireAuth } from "../auth/RequireAuth";
import { PublicLayout } from "../layouts/PublicLayout";
import { LandingPage } from "../pages/LandingPage";
import { FestivalsPage } from "../pages/FestivalsPage";
import { FestivalDetailsPage } from "../pages/FestivalDetailsPage";
import { ArtistsPage } from "../pages/ArtistsPage";
import { FestivalSchedulePage } from "../pages/FestivalSchedulePage";
import { PublicFestivalsPage } from "../pages/PublicFestivalsPage";
import { PublicFestivalPage } from "../pages/PublicFestivalPage";

export const router = createBrowserRouter([
  {
    path: "/",
    element: <PublicLayout />,
    children: [
      { index: true, element: <LandingPage /> },
      { path: "login", element: <LoginPage /> },
      { path: "register", element: <RegisterPage /> },
      { path: "festivals", element: <PublicFestivalsPage /> },
      { path: "festivals/:festivalId", element: <PublicFestivalPage /> },
    ],
  },
  {
    element: <RequireAuth />,
    children: [
      {
        path: "/organizer",
        element: <AppLayout />,
        children: [
          {
            index: true,
            element: <Navigate to="/organizer/schedule" replace />,
          },
          { path: "schedule", element: <SchedulePage /> },
          { path: "festivals", element: <FestivalsPage /> },
          { path: "festivals/:festivalId", element: <FestivalDetailsPage /> },
          {
            path: "festivals/:festivalId/schedule",
            element: <FestivalSchedulePage />,
          },
          { path: "artists", element: <ArtistsPage /> },
        ],
      },
    ],
  },
]);
